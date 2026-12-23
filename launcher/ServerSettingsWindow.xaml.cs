using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ResourceMapLauncher
{
    public partial class ServerSettingsWindow : Window
    {
        public ServerSettings Result { get; private set; }

        public ServerSettingsWindow(ServerSettings current)
        {
            InitializeComponent();
            HostBox.Text = string.IsNullOrWhiteSpace(current.host) ? ServerSettings.DefaultHost : current.host;
            PortBox.Text = current.port > 0 ? current.port.ToString() : ServerSettings.DefaultPort.ToString();
            Result = ServerSettings.CreateDefault();
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            var host = HostBox.Text.Trim();
            var port = PortBox.Text.Trim();
            Preview.Text = "http://" + (string.IsNullOrEmpty(host) ? ServerSettings.DefaultHost : host) +
                           ":" + (ServerSettings.TryParsePort(port, out var p) ? p.ToString() : port) + "/";
            RiskNote.Visibility = string.Equals(host, "0.0.0.0", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void HostBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Hint.Text = "";
            UpdatePreview();
        }

        private void PortBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Hint.Text = "";
            UpdatePreview();
        }

        private void UseLoopback_Click(object sender, RoutedEventArgs e) => HostBox.Text = "127.0.0.1";

        private void UseLocalhost_Click(object sender, RoutedEventArgs e) => HostBox.Text = "localhost";

        private void UseAll_Click(object sender, RoutedEventArgs e) => HostBox.Text = "0.0.0.0";

        private void UseDefaultPort_Click(object sender, RoutedEventArgs e) => PortBox.Text = ServerSettings.DefaultPort.ToString();

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var host = ServerSettings.NormalizeHost(HostBox.Text);
            if (!ServerSettings.IsHost(host))
            {
                Hint.Text = "监听地址不合法：请输入 IPv4 地址或主机名，不要带协议、端口或路径。";
                return;
            }
            if (!ServerSettings.TryParsePort(PortBox.Text, out var port))
            {
                Hint.Text = "端口必须是 1 – 65535 之间的整数。";
                return;
            }
            Result = new ServerSettings { host = host, port = port };
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (Root != null && Root.ActualWidth > 0 && Root.ActualHeight > 0)
                Root.Clip = new RectangleGeometry(new Rect(0, 0, Root.ActualWidth, Root.ActualHeight), 20, 20);
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            try { DragMove(); } catch { }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }
    }
}
