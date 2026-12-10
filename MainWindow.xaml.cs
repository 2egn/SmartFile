using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
		private PresetController presetController;
		private int conversionSequence; // 이전 작업의 지연된 진행 알림 구분
		
		/// <summary>메인 창 초기화 후 각 화면의 요청 이벤트와 조회 대리자 연결</summary>
		public MainWindow()
		{
			InitializeComponent();
			homeView.FileProcessRequest += HomeView_FileProcessRequest;
			homeView.FileStateGetter += FileStateGetter;
			homeView.FileListCleared += (sender, args) => FC.ClearFiles();
			convertView.FileStateGetter = FileStateGetter;
			convertView.ImageConvertRequest += ConvertView_ImageConvertRequest;
			compressView.FileStateGetter = FileStateGetter;
			compressView.CompressRequest += CompressView_CompressRequest;
			convertView.PresetSaveRequest += SavePresetRequested;
			compressView.PresetSaveRequest += SavePresetRequested;
			presetView.ReadPresets = () => presetController.Presets;
			presetView.ReadError = () => presetController.LoadError;
			presetView.FileStateGetter = FileStateGetter;
			presetView.ApplyRequest += ApplyPresetRequested;
			presetView.DeleteRequest += DeletePresetRequested;
			presetView.ReloadRequest += (sender, args) => { presetController.Load(); presetView.Refresh(); };
		}



		/// <summary> Home에서 전달된 파일 처리 요청 </summary>
		private void HomeView_FileProcessRequest(object sender, (IReadOnlyList<FileItem> files, OptionWindow.OptionResult result) args)
		{
			if (FC.ProcessState == FileController.FileProcessState.Processing)
			{
				MessageBox.Show("현재 파일 처리 중입니다. 완료 후 다시 시도해주세요.");
				return;
			}
			// 시작 시점의 요청 목록으로 교체
			FC.ReplaceFiles(args.files);
			if (args.result == OptionWindow.OptionResult.Convert)
				MenuChange(ContentType.Convert);
			else if (args.result == OptionWindow.OptionResult.Compress)
				MenuChange(ContentType.Compress);
		}

		/// <summary>변환 화면의 요청과 현재 옵션을 실제 변환 메서드로 전달</summary>
		private async void ConvertView_ImageConvertRequest(object sender,
			(IReadOnlyList<FileItem> files, string extension, string outputDirectory) args)
		{
			await RunImageConversion(args.files, args.extension, args.outputDirectory, convertView.ConversionOptions);
		}

		/// <summary>변환은 화면과 분리해 실행하고 진행/결과만 Result로 전달</summary>
		internal async Task RunImageConversion(IReadOnlyList<FileItem> files, string extension, string outputDirectory, TextConversionOptions textOptions = null)
		{
			if (files == null || files.Count == 0) return;
			if (!FC.TryStartProcess())
			{
				MessageBox.Show("현재 파일 처리 중입니다. 완료 후 다시 시도해주세요.");
				return;
			}
			int sequence = ++conversionSequence;
			bool clearFiles = false;
			SettingsBtn.IsEnabled = false;
			presetView.updateState();
			homeView.updateView();
			try
			{
				var snapshot = files.Select(file => file.CreateSnapshot()).ToList();
				var options = (textOptions ?? new TextConversionOptions()).CreateSnapshot();
				resultView.StartProcessing(snapshot, extension, outputDirectory);
				convertView.updateState();
				compressView.updateState();
				MenuChange(ContentType.Result);
				var progress = new Progress<ImageConvertResult>(result =>
				{
					if (sequence == conversionSequence && FC.ProcessState == FileController.FileProcessState.Processing)
						resultView.UpdateResult(result);
				});
				var converter = new FileConversionController();
				var results = await Task.Run(() => converter.ConvertFiles(snapshot, extension, outputDirectory, null, progress, options));
				resultView.CompleteProcessing(results);
				clearFiles = Properties.Settings.Default.ClearHomeAfterSuccess && results.Count > 0 && results.All(result => result.IsSuccess && string.IsNullOrEmpty(result.WarningMessage));
			}
			catch (Exception ex)
			{
				resultView.FailProcessing(ex.Message);
			}
			finally
			{
				FC.EndProcess();
				if (clearFiles) homeView.ClearFiles();
				homeView.updateView();
				SettingsBtn.IsEnabled = true;
				presetView.updateState();
				convertView.updateState();
				compressView.updateState();
			}
		}

		/// <summary>비교 창에서 확인한 결과만 저장하고 Result로 이동</summary>
		private async void CompressView_CompressRequest(object sender,
			(IReadOnlyList<FileItem> files, CompressionMode mode, int quality, string archiveName, string outputDirectory, bool keepOriginal) args)
		{
			if (!FC.TryStartProcess()) { MessageBox.Show("현재 파일 처리 중입니다. 완료 후 다시 시도해주세요."); return; }
			CompressionBatch batch = null;
			bool resultStarted = false;
			int sequence = ++conversionSequence;
			bool clearFiles = false;
			SettingsBtn.IsEnabled = false;
			presetView.updateState();
			homeView.updateView();
			try
			{
				convertView.updateState(); compressView.updateState();
				var preview = new CompressionPreviewWindow(args.files, args.mode, args.quality, args.archiveName, args.outputDirectory, args.keepOriginal) { Owner = this };
				if (preview.ShowDialog() != true) return;
				batch = preview.Batch;
				resultView.StartCompression(batch, args.outputDirectory);
				resultStarted = true;
				MenuChange(ContentType.Result);
				var progress = new Progress<ImageConvertResult>(result =>
				{
					if (sequence == conversionSequence && FC.ProcessState == FileController.FileProcessState.Processing)
						resultView.UpdateResult(result);
				});
				var results = await Task.Run(() => new FileCompressor().Save(batch, args.outputDirectory, progress, args.keepOriginal));
				resultView.CompleteProcessing(results);
				clearFiles = Properties.Settings.Default.ClearHomeAfterSuccess && results.Count > 0 && results.All(result => result.IsSuccess && string.IsNullOrEmpty(result.WarningMessage));
			}
			catch (Exception ex)
			{
				if (resultStarted) resultView.FailProcessing(ex.Message);
				else MessageBox.Show("압축을 시작하지 못했습니다: " + ex.Message);
			}
			finally
			{
				batch?.Dispose();
				FC.EndProcess();
				if (clearFiles) homeView.ClearFiles();
				homeView.updateView();
				SettingsBtn.IsEnabled = true;
				presetView.updateState();
				convertView.updateState(); compressView.updateState();
			}
		}

		/// <summary>프리셋 이름과 덮어쓰기 여부 확인 후 저장하고 목록 갱신</summary>
		private void SavePresetRequested(object sender, FilePreset preset)
		{
			if (FC.ProcessState == FileController.FileProcessState.Processing) return;

			var dialog = new PresetNameWindow(preset.Name) { Owner = this };
			if (dialog.ShowDialog() != true) return;

			preset.Name = dialog.PresetName;
			bool overwrite = presetController.ContainsName(preset.Name);

			if (overwrite && MessageBox.Show(this, "같은 이름의 프리셋을 현재 설정으로 바꿀까요?", "프리셋 저장", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
			try { 
				presetController.Save(preset, overwrite); presetView.Refresh();
				MessageBox.Show($"프리셋 [{preset.Name}]이(가) 저장되었습니다.");
			}
			catch (Exception ex) { MessageBox.Show(this, "프리셋을 저장하지 못했습니다: " + ex.Message); }
		}

		/// <summary>홈의 현재 파일과 프리셋 옵션을 준비하고 해당 작업 화면으로 이동</summary>
		private void ApplyPresetRequested(object sender, FilePreset preset)
		{
			if (FC.ProcessState == FileController.FileProcessState.Processing) return;
			// 홈의 현재 목록으로 준비만 수행. 파일 처리는 사용자가 시작 버튼을 누를 때 실행
			FC.ReplaceFiles(homeView.GetFilesSnapshot());
			if (preset.Kind == FilePresetKind.Convert)
			{
				convertView.ApplyPreset(preset); MenuChange(ContentType.Convert);
			}
			else
			{
				compressView.ApplyPreset(preset); MenuChange(ContentType.Compress);
			}
		}

		/// <summary>선택한 프리셋을 삭제하고 프리셋 화면 갱신</summary>
		private void DeletePresetRequested(object sender, FilePreset preset)
		{
			if (FC.ProcessState == FileController.FileProcessState.Processing) return;
			try { presetController.Delete(preset.Id); presetView.Refresh(); }
			catch (Exception ex) { MessageBox.Show(this, "프리셋을 삭제하지 못했습니다: " + ex.Message); }
		}

		/// <summary> FileController의 현재 상태를 가져오는 메소드 </summary>
		private FileController.FileProcessState FileStateGetter()
		{
			return FC.ProcessState;
		}

		/// <summary>메인 창 닫기</summary>
		private void CloseBtn_Click(object sender, RoutedEventArgs e) 
		=> this.Close();

		/// <summary>최대화 상태와 일반 창 상태 전환</summary>
		private void MaximizeBtn_Click(object sender, RoutedEventArgs e) 
		=> this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

		/// <summary>메인 창 최소화</summary>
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

		/// <summary>설정 창을 열고 저장한 기본값을 변환 및 압축 화면에 적용</summary>
		private void SettingsBtn_Click(object sender, RoutedEventArgs e)
		{
			if (FC.ProcessState == FileController.FileProcessState.Processing) return;
			var settingsWindow = new SettingsWindow() { Owner = this };
			if (settingsWindow.ShowDialog() != true) return;
			convertView.ApplySettings();
			compressView.ApplySettings();
		}

		/// <summary>프로그램 제목의 그래디언트를 반복해서 움직이도록 설정</summary>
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

		/// <summary>컨트롤러와 재사용할 화면 객체를 생성하고 홈 화면 표시</summary>
		private void MainFrame_Initialized(object sender, EventArgs e)
		{
			FC = new FileController();
			presetController = new PresetController();
			homeView = new Views.Home();
			convertView = new Views.Convert(() => FC.Files); // 파이
			compressView = new Views.Compress(() => FC.Files);
			presetView = new Views.Preset();
			resultView = new Views.Result();
			MenuChange(ContentType.Home);
		}

		/// <summary>중앙 화면을 교체하고 현재 메뉴 버튼의 상태와 색상 갱신</summary>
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
		/// <summary>홈 화면으로 이동</summary>
		private void HomeButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Home);
		/// <summary>파일 변환 화면으로 이동</summary>
		private void ConvertButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Convert);
		/// <summary>압축 화면으로 이동</summary>
		private void CompressButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Compress);
		/// <summary>프리셋 화면으로 이동</summary>
		private void PresetButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Preset);
		/// <summary>작업 결과 화면으로 이동</summary>
		private void ResultButton_Click(object sender, RoutedEventArgs e) 
		=> MenuChange(ContentType.Result);
	}
}
