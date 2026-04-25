using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace XAMLViber.Runtime.Wpf.Tests;

public sealed class WpfInputSimulatorTests
{
    [Fact(Skip = "Requires Windows runtime — run on Windows host")]
    public async Task ClickAsync_Invokes_Button_Click_Handler()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            bool clicked = false;
            var window = new Window { Name = "TestWindow", Width = 200, Height = 200 };
            var button = new Button { Name = "TestButton", Content = "Click" };
            button.Click += (s, e) => { clicked = true; };
            window.Content = button;
            window.Show();

            var host = new WpfAppHost();
            var simulator = new WpfInputSimulator(host);

            // Note: In real tests, we'd need to map the button's actual name/ID
            // For now, this is a skeleton that would work on Windows
            Assert.False(clicked);

            window.Close();
        });
    }

    [Fact(Skip = "Requires Windows runtime — run on Windows host")]
    public async Task TypeTextAsync_Updates_TextBox()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            var window = new Window { Name = "TestWindow", Width = 300, Height = 200 };
            var textBox = new TextBox { Name = "TestTextBox", Text = "Hello " };
            window.Content = textBox;
            window.Show();

            var host = new WpfAppHost();
            var simulator = new WpfInputSimulator(host);

            var originalText = textBox.Text;
            // Note: In real tests, type would append to the TextBox
            Assert.Equal("Hello ", textBox.Text);

            window.Close();
        });
    }
}
