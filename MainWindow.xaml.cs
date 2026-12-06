using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SmartFile.Controller;

namespace SmartFile
{
	/// <summary>
	/// MainWindow.xaml에 대한 상호 작용 논리
	/// </summary>
	
	public partial class MainWindow : Window
	{
		private enum ContentType
		{
			Home, Convert, Compress, Preset, Result, Unknown
		}
		ContentType ContentState = ContentType.Unknown;

		private Views.Home homeView;
		private Views.Convert convertView;
		private Views.Compress compressView;
		private Views.Preset presetView;
		private Views.Result resultView;
		private FileController FC;
		
		public MainWindow()
		{
			InitializeComponent();
			homeView.FileProcessRequest += HomeView_FileProcessRequest;
			homeView.FileStateGetter += FileStateGetter;
		}



		/// <summary> Home에서 전달된 파일 처리 요청 </summary>
		private void HomeView_FileProcessRequest(object sender, (IReadOnlyList<FileItem> files, OptionWindow.OptionResult result) args)
		{
			// 시작 시점의 요청 목록으로 교체
			FC.ReplaceFiles(args.files);
			if (args.result == OptionWindow.OptionResult.Convert)
				MenuChange(ContentType.Convert);
			else if (args.result == OptionWindow.OptionResult.Compress)
				MenuChange(ContentType.Compress);
		}

		/// <summary> FileController의 현재 상태를 가져오는 메소드 </summary>
		private FileController.FileProcessState FileStateGetter()
		{
			return FC.ProcessState;
		}

		private void CloseBtn_Click(object sender, RoutedEventArgs e) 
		=> this.Close();

		private void MaximizeBtn_Click(object sender, RoutedEventArgs e) 
		=> this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

		private void MinimizeBtn_Click(object sender, RoutedEventArgs e) 
		=> this.WindowState = WindowState.Minimized;

		/// <summary> 최대화면/일반화면 전환 시 버튼 아이콘 변경 </summary>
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

		private void titleLabel_Initialized(object sender, EventArgs e)
		{
			//https://learn.microsoft.com/ko-kr/dotnet/desktop/wpf/graphics-multimedia/how-to-animate-a-property-by-using-an-animationclock
			//이거 참고해서 RadialGradientBrush의 TranslateTransform.X를 애니메이션으로 움직이게 구현
			//TranslateTransform의 DepenedencyProperty 접근되는 자동완성 찾는다고 시간 좀 씀
			DoubleAnimation gradientAnimation = new DoubleAnimation
			{
				From = 0,
				To = 1210,
				Duration = TimeSpan.FromSeconds(20),
				RepeatBehavior = RepeatBehavior.Forever
			};

			AnimationClock grClock = gradientAnimation.CreateClock(); 
			((TranslateTransform)((titleLabel.Foreground as RadialGradientBrush).Transform)).ApplyAnimationClock(TranslateTransform.XProperty, grClock);
		}

		private void MainFrame_Initialized(object sender, EventArgs e)
		{
			homeView = new Views.Home();
			convertView = new Views.Convert(() => FC.Files); // 파이
			compressView = new Views.Compress();
			presetView = new Views.Preset();
			resultView = new Views.Result();
			FC = new FileController();
			MenuChange(ContentType.Home);
		}

		private void MenuChange(ContentType contentType)
		{
			if (ContentState == contentType) return;
			ContentState = contentType;

			switch (ContentState)
			{
				case ContentType.Home:
					homeView.updateView();
					MainContent.Content = homeView;
					break;
				case ContentType.Convert:
					MainContent.Content = convertView;
					break;
				case ContentType.Compress:
					MainContent.Content = compressView;
					break;
				case ContentType.Preset:
					MainContent.Content = presetView;
					break;
				case ContentType.Result:
					MainContent.Content = resultView;
					break;
			}
			// 버튼 인터렉션 : 색상 다시 그리기
			int i = 0; 
			foreach (Button btn in SideBtnPanel.Children.OfType<Button>().ToList())
			{
				btn.IsEnabled = (int)ContentState != i++;
				btn.Background = btn.IsEnabled ? new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)) : new SolidColorBrush(Color.FromArgb(40, 150, 150, 150));
				(btn.Content as StackPanel).Children.OfType<SvgIcon>().First().Foreground = btn.IsEnabled ? new SolidColorBrush(Colors.Gray) : new SolidColorBrush(Colors.White);
			}
		}
		private void HomeButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Home);
		private void ConvertButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Convert);
		private void CompressButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Compress);
		private void PresetButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Preset);
		private void ResultButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Result);
	}
}
