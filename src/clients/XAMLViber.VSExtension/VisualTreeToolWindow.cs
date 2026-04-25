using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualStudio.Extensibility.UI;
using XAMLViber.Protocol;

namespace XAMLViber.VSExtension;

/// <summary>
/// Tool window for the visual tree inspector.
/// Displays the XAML hierarchy of the running application in a WPF TreeView.
/// </summary>
public sealed class VisualTreeToolWindow : ToolWindow
{
    private DaemonConnection? _daemonConnection;
    private TreeView? _treeView;

    public override FrameworkElement GetContent(IServiceProvider serviceProvider)
    {
        // Create a simple tree view for displaying visual tree
        _treeView = new TreeView
        {
            Margin = new Thickness(4),
            Background = SystemColors.WindowBrush,
            Foreground = SystemColors.WindowTextBrush,
        };

        // Placeholder: tree population happens in ShowAsync
        var rootItem = new TreeViewItem { Header = "Loading...", IsExpanded = true };
        _treeView.Items.Add(rootItem);

        return _treeView;
    }

    public async Task ShowAsync(CancellationToken cancellationToken = default)
    {
        if (_daemonConnection == null)
        {
            // In a real implementation, this would be injected or discovered
            return;
        }

        try
        {
            // Fetch visual tree from daemon
            var result = await _daemonConnection.CallToolAsync(
                "get_visual_tree",
                System.Text.Json.JsonDocument.Parse("{}"),
                cancellationToken
            );

            if (!result.IsError && _treeView != null)
            {
                _treeView.Items.Clear();

                // Parse and display the tree
                if (result.Content is System.Text.Json.JsonElement element)
                {
                    var rootNode = ParseVisualElement(element);
                    if (rootNode != null)
                    {
                        _treeView.Items.Add(CreateTreeViewItem(rootNode));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load visual tree: {ex}");
        }
    }

    private TreeViewItem CreateTreeViewItem(VisualElement element)
    {
        var label = element.Name != null ? $"{element.TypeName} — {element.Name}" : element.TypeName;
        var item = new TreeViewItem { Header = label };

        if (element.Children != null && element.Children.Count > 0)
        {
            foreach (var child in element.Children)
            {
                item.Items.Add(CreateTreeViewItem(child));
            }
        }

        return item;
    }

    private static VisualElement? ParseVisualElement(System.Text.Json.JsonElement element)
    {
        // Parse the JSON element into a VisualElement
        // This is a simplified version; real implementation would handle all fields
        if (!element.TryGetProperty("typeName", out var typeNameProp))
        {
            return null;
        }

        var typeName = typeNameProp.GetString() ?? "Unknown";
        var name = element.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;

        var children = new List<VisualElement>();
        if (element.TryGetProperty("children", out var childrenProp) && childrenProp.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var child in childrenProp.EnumerateArray())
            {
                var parsedChild = ParseVisualElement(child);
                if (parsedChild != null)
                {
                    children.Add(parsedChild);
                }
            }
        }

        return new VisualElement
        {
            TypeName = typeName,
            Name = name,
            Children = children.Count > 0 ? children : null,
        };
    }

    private sealed class VisualElement
    {
        public required string TypeName { get; init; }
        public string? Name { get; init; }
        public List<VisualElement>? Children { get; init; }
    }
}
