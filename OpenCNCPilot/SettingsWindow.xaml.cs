using OpenCNCPilot.Communication;
using OpenCNCPilot.Util;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Management;
using System.Windows;
using System.Windows.Controls;

namespace OpenCNCPilot
{
	/// <summary>
	/// Interaction logic for SettingsWindow.xaml
	/// </summary>
	public partial class SettingsWindow : Window
	{
		// Button size presets (LayoutTransform scale applied to styleButton).
		private const double ButtonScaleSmall = 1.0;
		private const double ButtonScaleMedium = 1.4;
		private const double ButtonScaleLarge = 1.9;

		public SettingsWindow()
		{

			InitializeComponent();

			ComboBoxSerialPort_DropDownOpened(null, null);

			comboBoxConnectionType.ItemsSource = Enum.GetValues(typeof(ConnectionType)).Cast<ConnectionType>();

			InitButtonSizeSelection();
		}

		private void InitButtonSizeSelection()
		{
			double scale = Properties.Settings.Default.ButtonScale;

			if (scale >= ButtonScaleLarge)
				RadioButtonSizeLarge.IsChecked = true;
			else if (scale >= ButtonScaleMedium)
				RadioButtonSizeMedium.IsChecked = true;
			else
				RadioButtonSizeSmall.IsChecked = true;
		}

		private void RadioButtonButtonSize_Checked(object sender, RoutedEventArgs e)
		{
			double scale;

			if (sender == RadioButtonSizeLarge)
				scale = ButtonScaleLarge;
			else if (sender == RadioButtonSizeMedium)
				scale = ButtonScaleMedium;
			else
				scale = ButtonScaleSmall;

			Properties.Settings.Default.ButtonScale = scale;
		}

		private void ComboBoxSerialPort_DropDownOpened(object sender, EventArgs e)
		{
			ComboBoxSerialPort.Items.Clear();

			Dictionary<string, string> ports = new Dictionary<string, string>();

			try
			{
				ManagementObjectSearcher searcher = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_SerialPort");
				foreach (ManagementObject queryObj in searcher.Get())
				{
					string id = queryObj["DeviceID"] as string;
					string name = queryObj["Name"] as string;

					ports.Add(id, name);
				}
			}
			catch (ManagementException ex)
			{
				MessageBox.Show("An error occurred while querying for WMI data: " + ex.Message);
			}

			// fix error of some boards not being listed properly
			foreach (string port in SerialPort.GetPortNames())
			{
				if (!ports.ContainsKey(port))
				{
					ports.Add(port, port);
				}
			}

			foreach (var port in ports)
			{
				ComboBoxSerialPort.Items.Add(new ComboBoxItem() { Content = port.Value, Tag = port.Key });
			}
		}

		private void Window_Closed(object sender, EventArgs e)
		{
			Properties.Settings.Default.Save();
		}

        private void FirmwareType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
			Util.GrblCodeTranslator.Reload();
        }
    }
}
