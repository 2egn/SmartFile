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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SmartFile
{
	/// <summary>
	/// MainWindow.xaml에 대한 상호 작용 논리
	/// </summary>
	public partial class MainWindow : Window
	{
		public MainWindow()
		{
			InitializeComponent();
		}

		private void CloseBtn_Click(object sender, RoutedEventArgs e)
		{
			this.Close();
		}

		private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
		{
			this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;	
		}

		/// <summary>
		/// 최대화면/일반화면 전환 시 버튼 아이콘 변경
		/// </summary>

		private void Window_StateChanged(object sender, EventArgs e)
		{
			if (this.WindowState == WindowState.Maximized)
			{
				this.MaximizeBtn.SvgPath = "Resources\\Icons\\icon_Restore.svg";
				
			}
			else if(this.WindowState == WindowState.Normal)
			{
				this.MaximizeBtn.SvgPath = "Resources\\Icons\\icon_Maximize.svg";
			}
		}

		private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
		{
			this.WindowState = WindowState.Minimized;
		}
	}
}
