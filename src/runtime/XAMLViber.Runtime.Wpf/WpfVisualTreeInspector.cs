using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;
using Rect = XAMLViber.Protocol.Dto.Rect;

#pragma warning disable CA1310, CA1866, CA1822, CA1510

namespace XAMLViber.Runtime.Wpf;

public sealed class WpfVisualTreeInspector : IVisualTreeInspector
{
    private readonly IAppHost _host;
    private readonly Dictionary<int, string> _idMap = new();
    private int _nextId = 1;

    public WpfVisualTreeInspector(IAppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public async Task<VisualTreeNode> GetRootAsync(CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync<VisualTreeNode>(
            () => Task.FromResult(GetRootSync()),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<VisualTreeNode?> GetElementAsync(string elementId, CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync<VisualTreeNode?>(
            () => Task.FromResult(GetElementSync(elementId)),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<VisualTreeNode>> QueryAsync(string selector, CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync<IReadOnlyList<VisualTreeNode>>(
            () => Task.FromResult(QuerySync(selector)),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ElementProperty>> GetPropertiesAsync(string elementId, CancellationToken cancellationToken = default)
    {
        return await _host.RunOnUiThreadAsync<IReadOnlyList<ElementProperty>>(
            () => Task.FromResult(GetPropertiesSync(elementId)),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task SetPropertyAsync(string elementId, string propertyName, string? value, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(
            () => { SetPropertySync(elementId, propertyName, value); return Task.CompletedTask; },
            cancellationToken).ConfigureAwait(false);
    }

    private VisualTreeNode GetRootSync()
    {
        var mainWindow = _host.GetMainWindow() as DependencyObject
            ?? throw new InvalidOperationException("Main window not found.");
        return SerializeElement(mainWindow);
    }

    private VisualTreeNode? GetElementSync(string elementId)
    {
        var root = _host.GetMainWindow() as DependencyObject;
        if (root == null) return null;
        return FindElementById(root, elementId);
    }

    private IReadOnlyList<VisualTreeNode> QuerySync(string selector)
    {
        var root = _host.GetMainWindow() as DependencyObject;
        if (root == null) return Array.Empty<VisualTreeNode>();

        // Simple selector parsing: "Type[Name='value']"
        var typeName = selector;
        var attributeFilter = (string?)null;
        var attributeValue = (string?)null;

        var bracketIdx = selector.IndexOf('[');
        if (bracketIdx >= 0)
        {
            typeName = selector.Substring(0, bracketIdx);
            var attrPart = selector.Substring(bracketIdx + 1);
            if (attrPart.EndsWith("]", StringComparison.Ordinal))
            {
                attrPart = attrPart.Substring(0, attrPart.Length - 1);
            }

            var eqIdx = attrPart.IndexOf('=');
            if (eqIdx >= 0)
            {
                attributeFilter = attrPart.Substring(0, eqIdx).Trim();
                attributeValue = attrPart.Substring(eqIdx + 1).Trim().Trim('\'', '"');
            }
        }

        var matches = new List<VisualTreeNode>();
        CollectMatches(root, typeName, attributeFilter, attributeValue, matches);
        return matches;
    }

    private IReadOnlyList<ElementProperty> GetPropertiesSync(string elementId)
    {
        var root = _host.GetMainWindow() as DependencyObject;
        if (root == null) return Array.Empty<ElementProperty>();

        var element = FindElementByIdDirect(root, elementId) as DependencyObject;
        if (element == null) return Array.Empty<ElementProperty>();

        return ExtractProperties(element);
    }

    private void SetPropertySync(string elementId, string propertyName, string? value)
    {
        var root = _host.GetMainWindow() as DependencyObject;
        if (root == null) return;

        var element = FindElementByIdDirect(root, elementId) as DependencyObject;
        if (element == null) return;

        try
        {
            var prop = element.GetType().GetProperty(propertyName);
            if (prop != null && prop.CanWrite)
            {
                var propType = prop.PropertyType;
                var convertedValue = value == null ? null : Convert.ChangeType(value, propType);
                prop.SetValue(element, convertedValue);
            }
        }
        catch { }
    }

    private VisualTreeNode SerializeElement(DependencyObject element)
    {
        var id = GetOrCreateId(element);
        var typeName = element.GetType().Name;
        var name = GetElementName(element);
        var automationId = GetAutomationId(element);
        var bounds = GetBounds(element);
        var isVisible = GetIsVisible(element);
        var isEnabled = GetIsEnabled(element);

        var children = new List<VisualTreeNode>();
        var childCount = VisualTreeHelper.GetChildrenCount(element);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(element, i);
            children.Add(SerializeElement(child));
        }

        var attributes = new Dictionary<string, string>();
        if (element is ContentControl cc && cc.Content is string contentStr)
        {
            attributes["Content"] = contentStr;
        }
        if (element is TextBlock tb)
        {
            attributes["Text"] = tb.Text ?? "";
        }
        if (element is TextBox txb)
        {
            attributes["Text"] = txb.Text ?? "";
        }
        if (element is ToggleButton tgb)
        {
            attributes["IsChecked"] = tgb.IsChecked?.ToString() ?? "False";
        }

        return new VisualTreeNode(
            Id: id,
            TypeName: typeName,
            Name: name,
            AutomationId: automationId,
            Bounds: bounds,
            IsVisible: isVisible,
            IsEnabled: isEnabled,
            Children: children,
            Attributes: attributes.Count > 0 ? attributes : null);
    }

    private string GetOrCreateId(DependencyObject element)
    {
        var objHash = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(element);
        if (!_idMap.TryGetValue(objHash, out var id))
        {
            id = $"elem_{_nextId++}";
            _idMap[objHash] = id;
        }
        return id;
    }

    private string? GetElementName(DependencyObject element)
    {
        if (element is FrameworkElement fe)
        {
            return string.IsNullOrEmpty(fe.Name) ? null : fe.Name;
        }
        return null;
    }

    private string? GetAutomationId(DependencyObject element)
    {
        if (element is UIElement uie)
        {
            var automationId = AutomationProperties.GetAutomationId(uie);
            return string.IsNullOrEmpty(automationId) ? null : automationId;
        }
        return null;
    }

    private Rect GetBounds(DependencyObject element)
    {
        if (element is not UIElement uie)
        {
            return new Rect(0, 0, 0, 0);
        }

        try
        {
            var bounds = VisualTreeHelper.GetDescendantBounds(uie);
            return new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }
        catch
        {
            return new Rect(0, 0, 0, 0);
        }
    }

    private bool GetIsVisible(DependencyObject element)
    {
        if (element is UIElement uie)
        {
            return uie.Visibility == Visibility.Visible;
        }
        return true;
    }

    private bool GetIsEnabled(DependencyObject element)
    {
        if (element is UIElement uie)
        {
            return uie.IsEnabled;
        }
        return true;
    }

    private VisualTreeNode? FindElementById(DependencyObject root, string elementId)
    {
        if (GetOrCreateId(root) == elementId)
        {
            return SerializeElement(root);
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            var result = FindElementById(child, elementId);
            if (result != null) return result;
        }

        return null;
    }

    private DependencyObject? FindElementByIdDirect(DependencyObject root, string elementId)
    {
        if (GetOrCreateId(root) == elementId)
        {
            return root;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            var result = FindElementByIdDirect(child, elementId);
            if (result != null) return result;
        }

        return null;
    }

    private void CollectMatches(DependencyObject root, string typeName, string? attributeFilter, string? attributeValue, List<VisualTreeNode> matches)
    {
        if (root.GetType().Name == typeName)
        {
            var node = SerializeElement(root);
            if (attributeFilter == null || CheckAttribute(node, attributeFilter, attributeValue))
            {
                matches.Add(node);
            }
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            CollectMatches(child, typeName, attributeFilter, attributeValue, matches);
        }
    }

    private bool CheckAttribute(VisualTreeNode node, string attributeName, string? attributeValue)
    {
        if (attributeName == "Name")
        {
            return node.Name == attributeValue;
        }

        if (node.Attributes != null && node.Attributes.TryGetValue(attributeName, out var val))
        {
            return val == attributeValue;
        }

        return false;
    }

    private IReadOnlyList<ElementProperty> ExtractProperties(DependencyObject element)
    {
        var properties = new List<ElementProperty>();
        var elementType = element.GetType();

        var props = elementType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        foreach (var prop in props)
        {
            try
            {
                var value = prop.GetValue(element);
                properties.Add(new ElementProperty(
                    Name: prop.Name,
                    TypeName: prop.PropertyType.Name,
                    Value: value?.ToString(),
                    Source: PropertyValueSource.LocalValue,
                    CanWrite: prop.CanWrite));
            }
            catch { }
        }

        return properties;
    }
}
