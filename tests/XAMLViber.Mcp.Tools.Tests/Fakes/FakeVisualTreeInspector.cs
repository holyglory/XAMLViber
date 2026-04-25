using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Mcp.Tools.Tests.Fakes;

public sealed class FakeVisualTreeInspector : IVisualTreeInspector
{
    private readonly Dictionary<string, VisualTreeNode> _elements = new();

    public FakeVisualTreeInspector()
    {
        // Set up default root
        var root = new VisualTreeNode(
            Id: "root",
            TypeName: "Window",
            Name: "MainWindow",
            AutomationId: null,
            Bounds: new Rect(0, 0, 800, 600),
            IsVisible: true,
            IsEnabled: true,
            Children: new[]
            {
                new VisualTreeNode(
                    Id: "button1",
                    TypeName: "Button",
                    Name: "SubmitButton",
                    AutomationId: "btnSubmit",
                    Bounds: new Rect(10, 10, 100, 30),
                    IsVisible: true,
                    IsEnabled: true,
                    Children: Array.Empty<VisualTreeNode>())
            });

        _elements["root"] = root;
        _elements["button1"] = root.Children[0];
    }

    public Func<Task<VisualTreeNode>>? OnGetRoot { get; set; }
    public Func<string, Task<VisualTreeNode?>>? OnGetElement { get; set; }

    public Task<VisualTreeNode> GetRootAsync(CancellationToken cancellationToken = default)
    {
        if (OnGetRoot != null)
            return OnGetRoot();

        return Task.FromResult(_elements["root"]);
    }

    public Task<VisualTreeNode?> GetElementAsync(string elementId, CancellationToken cancellationToken = default)
    {
        if (OnGetElement != null)
            return OnGetElement(elementId);

        return Task.FromResult(_elements.TryGetValue(elementId, out var node) ? node : null);
    }

    public Task<IReadOnlyList<VisualTreeNode>> QueryAsync(string selector, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<ElementProperty>> GetPropertiesAsync(string elementId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task SetPropertyAsync(string elementId, string propertyName, string? value, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public void SetElement(string elementId, VisualTreeNode node)
    {
        _elements[elementId] = node;
    }
}
