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
using System.Windows.Shell;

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

		private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
		{
			this.WindowState = WindowState.Minimized;
		}
		/// <summary>
		/// 최대화면/일반화면 전환 시 버튼 아이콘 변경
		/// </summary>

		private void Window_StateChanged(object sender, EventArgs e)
		{ // CornerRadius와 BorderThickness 바꾸는 이유 : 최대화면 창 잘림 방지
			if (this.WindowState == WindowState.Maximized)
			{
				this.WinChrome.CornerRadius = new CornerRadius(0);
				this.MainFrame.BorderThickness = new Thickness(8);
				this.MaximizeIcon.SvgPath = "Resources\\Icons\\icon_Restore.svg";
				
			}
			else if(this.WindowState == WindowState.Normal)
			{
				this.WinChrome.CornerRadius = new CornerRadius(15);
				this.MainFrame.BorderThickness = new Thickness(0);
				this.MaximizeIcon.SvgPath = "Resources\\Icons\\icon_Maximize.svg";
			}
		}

		private void SettingsBtn_Click(object sender, RoutedEventArgs e)
		{
			//todo: 설정 버튼 클릭 시 동작 구현
		}

		private void HomeButton_Click(object sender, RoutedEventArgs e)
		{
			//todo: 홈 버튼 클릭 시 동작 구현
		}

		private void MainWindowBtns_MouseEnter(object sender, MouseEventArgs e)
		{
			if (sender is Button button)
			{
				
			}
		}
	}
}
