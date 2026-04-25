using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace XAMLViber.Runtime.Wpf.Tests;

public sealed class VisualTreeInspectorTests
{
    [Fact(Skip = "Requires Windows runtime — run on Windows host")]
    public async Task GetRoot_Returns_Main_Window()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            var window = new Window { Name = "TestWindow", Width = 200, Height = 200 };
            window.Show();

            var host = new WpfAppHost();
            var inspector = new WpfVisualTreeInspector(host);

            var root = await inspector.GetRootAsync();

            Assert.NotNull(root);
            Assert.Equal("Window", root.TypeName);
            window.Close();
        });
    }

    [Fact(Skip = "Requires Windows runtime — run on Windows host")]
    public async Task Query_Returns_Matching_Elements()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            var window = new Window { Name = "TestWindow", Width = 400, Height = 300 };
            var button = new Button { Name = "TestButton", Content = "Click me" };
            window.Content = button;
            window.Show();

            var host = new WpfAppHost();
            var inspector = new WpfVisualTreeInspector(host);

            var matches = await inspector.QueryAsync("Button[Name='TestButton']");

            Assert.NotEmpty(matches);
            Assert.Single(matches);
            Assert.Equal("Button", matches[0].TypeName);
            window.Close();
        });
    }
}
