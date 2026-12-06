using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SmartFile
{
	/// <summary>
	/// OptionWindow.xaml에 대한 상호 작용 논리
	/// </summary>
	public partial class OptionWindow : Window
	{
		public OptionWindow() => InitializeComponent();

		internal OptionResult Result { get; private set; } = OptionResult.Cancel;

		internal enum OptionResult
		{
				Convert, Compress, Cancel
		}
		private void CloseBtn_Click(object sender, RoutedEventArgs e) => this.Close();

		private void ConvertBtn_Click(object sender, RoutedEventArgs e)
		{
			Result = OptionResult.Convert;
			this.Close();
		}

		private void CompressBtn_Click(object sender, RoutedEventArgs e)
		{
			Result = OptionResult.Compress;
			this.Close();
		}
	}
}
