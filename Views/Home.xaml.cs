using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SmartFile.Controller;
using Path = System.IO.Path;

namespace SmartFile.Views
{
	/// <summary>파일을 모아 처리 요청을 준비하는 홈 화면</summary>
	public partial class Home : UserControl
	{
		private readonly ConversionFormats formats = new ConversionFormats();
		private const int MaxFileCount = 20;  // 최대 허용 파일 개수
		private readonly Dictionary<string, FileItem> pendingFiles =
			new Dictionary<string, FileItem>(StringComparer.OrdinalIgnoreCase);

		internal event EventHandler<(IReadOnlyList<FileItem> files, OptionWindow.OptionResult result)> FileProcessRequest; // Home의 임시 파일 목록을 FileController로 전달하는 이벤트
		internal event EventHandler FileListCleared; // 홈 목록 초기화를 MainWindow에 알림
		internal Func<FileController.FileProcessState> FileStateGetter; // MainWindow에서 FileController의 상태를 가져오는 대리자
		/// <summary>홈 화면 초기화 후 준비 목록의 표시 상태 갱신</summary>
		public Home()
		{
			InitializeComponent();
			updateView();
		}

		/// <summary>홈에서 준비한 파일들을 복사해 읽기 전용 목록으로 반환</summary>
		internal IReadOnlyList<FileItem> GetFilesSnapshot() => pendingFiles.Values.Select(x => x.CreateSnapshot()).ToList().AsReadOnly();

		/// <summary>지원 형식의 파일을 선택받아 공통 추가 메서드로 전달</summary>
		private void FileBtn_Click(object sender, RoutedEventArgs e)
		{
			var dialog = new OpenFileDialog
			{
				Multiselect = true,
				Filter = "지원하는 파일|" + string.Join(";", formats.InputExtensions.Select(x => "*." + x))
			};

			if (dialog.ShowDialog() == true)
			{
				string notice = AddFiles(dialog.FileNames);
				if (notice != null) MessageBox.Show(notice);
			}
		}

		/// <summary>
		/// Home의 임시 파일 목록에 새 파일 추가
		/// 이미 존재하는 파일이 추가된 경우에는 기존 파일 교체 처리
		/// 제외/개수 제한 안내를 반환하고 호출한 화면 이벤트에서 한 번 표시
		/// </summary>
		internal string AddFiles(IEnumerable<string> paths)
		{
			if (paths == null) return null;

			bool limitReached = false;
			int unsupportedCount = 0;
			foreach (string path in paths)
			{
				try
				{
					string fullPath = Path.GetFullPath(path);
					if (!IsSupportedFile(fullPath))
					{
						unsupportedCount++;
						continue;
					}
					if (!pendingFiles.ContainsKey(fullPath) && pendingFiles.Count >= MaxFileCount)
					{ // 최대 허용 개수 초과면서 이미 존재하는 파일 갱신 하는 경우가 아니라면 최대 개수 초과 안내
						limitReached = true;
						continue; // 컨티뉴 시키는 이유는 초과가 발생하고 뒤에 오는 파일이 이미 존재하는 파일의 갱신 요청일 수도 있어서
					}

					// 파일 정보 읽기에 성공한 경우에만 기존 항목을 교체
					var item = new FileItem(fullPath);
					pendingFiles[item.FilePath] = item;
				}
				catch (Exception ex) 
				{
					MessageBox.Show(ex.Message); 
				}
			}

			updateView();
			var notices = new List<string>();
			if (unsupportedCount > 0) notices.Add("지원하지 않는 파일 " + unsupportedCount + "개를 제외했습니다.");
			if (limitReached) notices.Add("파일은 최대 " + MaxFileCount + "개까지 추가할 수 있습니다.");
			return notices.Count > 0 ? string.Join("\n", notices) : null;
		}

		/// <summary>확장자 검사는 대소문자를 구분하지 않으며 폴더는 파일 목록에 포함하지 않음</summary>
		private bool IsSupportedFile(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || Directory.Exists(path)) return false;
			try
			{
				return formats.InputExtensions.Contains(Path.GetExtension(path).TrimStart('.'), StringComparer.OrdinalIgnoreCase);
			}
			catch (ArgumentException) { return false; }
			catch (NotSupportedException) { return false; }
		}

		/// <summary>파일의 추가/삭제에 따른 시각적인 변화 반영하는 메소드</summary>
		internal void updateView()
		{
			var items = pendingFiles.Values.ToList();
			bool hasFiles = items.Count > 0;
			// 파일 존재 여부에 따라 보이는 컨트롤 전환
			fileDropContainer.Visibility = hasFiles ? Visibility.Collapsed : Visibility.Visible;
			fileListContainer.Visibility = hasFiles ? Visibility.Visible : Visibility.Collapsed;
			fileListItemsControl.ItemsSource = items; // 아이템리스트에 바인딩
			DetailsHost.SetFiles(items);
			fSizeLabel.DataContext = items.Sum(item => item.FileSize); // 이걸 dataContext로 보내는 이유는 컨버터를 거쳐서 출력되기 때문 
			fLimitLabel.Content = items.Count;
			StartBtn.IsEnabled = hasFiles; StartBtn.Background = StartBtn.IsEnabled ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Gray);
			FileBtn_Alt.IsEnabled = items.Count < MaxFileCount; fPlusIcon.Foreground = FileBtn_Alt.IsEnabled ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Gray);
			ResetBtn.IsEnabled = hasFiles && FileStateGetter?.Invoke() != FileController.FileProcessState.Processing; ResetIcon.Foreground = ResetBtn.IsEnabled ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Gray);
			fLimitGradient.EndPoint = new Point(100-(100 * items.Count / MaxFileCount),0); // 남은 공간 비율을 0~100으로 계산해서 그라데이션 브러쉬에 전달
		}

		/// <summary>클릭한 파일을 상세정보 패널에 표시</summary>
		private void FileRow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
		{
			if (sender is FrameworkElement row && row.DataContext is FileItem file) DetailsHost.SelectFile(file);
		}

		/// <summary> 파일 리스트 내의 파일 개별 제거 </summary>
		private void DeleteFile_Click(object sender, RoutedEventArgs e)
		{
			var button = sender as Button;
			var item = button == null ? null : button.DataContext as FileItem;
			if (item == null) return;

			pendingFiles.Remove(item.FilePath);
			updateView();
		}


		/// <summary> 파일 리스트 초기화 </summary>
		private void ResetBtn_Click(object sender, RoutedEventArgs e) => ClearFiles();

		/// <summary>홈에서 준비한 파일 목록과 표시 상태 초기화</summary>
		internal void ClearFiles()
		{
			if (FileStateGetter?.Invoke() == FileController.FileProcessState.Processing) return;
			pendingFiles.Clear();
			updateView();
			FileListCleared?.Invoke(this, EventArgs.Empty);
		}

		/// <summary> 파일을 드래그해서 영역 위에 올린 상태일 때 발생하는 이벤트 </summary>
		private void fileDropContainer_DragOver(object sender, DragEventArgs e)
		{
			string[] paths = e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null;
			e.Effects = paths != null && paths.Any(IsSupportedFile)
				&& (e.AllowedEffects & DragDropEffects.Copy) != 0
				? DragDropEffects.Copy : DragDropEffects.None;
			dragHighlight.Fill = e.Effects == DragDropEffects.Copy
				? new SolidColorBrush(Color.FromArgb(40, 150, 150, 150)) : Brushes.Transparent;
			e.Handled = true; // 내부 컨트롤이 드롭 가능 표시를 덮어쓰지 않게 처리
		}
		
		/// <summary> DragOver 이벤트 후 파일을 해당 영역에 놓을 때 발생하는 이벤트 </summary>
		private void fileDropContainer_Drop(object sender, DragEventArgs e)
		{
			
			// 목록 전환이나 오류 안내 전에 강조를 먼저 해제
			dragHighlight.Fill = Brushes.Transparent;
			e.Effects = DragDropEffects.None;
			e.Handled = true;
			if (!e.Data.GetDataPresent(DataFormats.FileDrop)
				|| (e.AllowedEffects & DragDropEffects.Copy) == 0) return;

			string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
			if (paths == null) return;

			e.Effects = paths.Any(IsSupportedFile) ? DragDropEffects.Copy : DragDropEffects.None;
			string notice = AddFiles(paths);
			if (notice != null) MessageBox.Show(notice);
		}

		/// <summary> 드래그 나갈 때 발생 </summary>
		private void fileDropContainer_DragLeave(object sender, DragEventArgs e)
		{
			// 자식 컨트롤 사이의 이동으로 발생한 DragLeave는 무시
			Point position = e.GetPosition(fileDragContainer);
			if (position.X >= 0 && position.X < fileDragContainer.ActualWidth
				&& position.Y >= 0 && position.Y < fileDragContainer.ActualHeight) return;


			dragHighlight.Fill = Brushes.Transparent;
		}

		/// <summary>작업 방식을 선택받고 현재 준비 목록의 스냅샷으로 처리 요청</summary>
		private void StartBtn_Click(object sender, RoutedEventArgs e)
		{
			if (pendingFiles.Count == 0) return;

			if(FileStateGetter.Invoke() == FileController.FileProcessState.Processing)
			{
				MessageBox.Show("현재 파일 처리 중입니다. 완료 후 다시 시도해주세요.");
				return;
			}

			OptionWindow optionWindow = new OptionWindow();
			// 이 화면 다이얼로그 창 열려있는 동안 비활성화 처리
			this.IsHitTestVisible = false; // 옵션창이 열려 있는 동안 Home 화면 클릭 방지
			this.Effect = new System.Windows.Media.Effects.BlurEffect() { Radius = 5 }; // 옵션창이 열려 있는 동안 Home 화면 블러 처리
			optionWindow.ShowDialog();
			// 비활성화 해제
			this.IsHitTestVisible = true; 
			this.Effect = null; 
			OptionWindow.OptionResult res = optionWindow.Result;

			if(res == OptionWindow.OptionResult.Cancel) return;

			// 컬렉션과 항목 모두 복사하여 이후 Home 편집이 요청에 영향을 주지 않도록 처리
			IReadOnlyList<FileItem> snapshot = pendingFiles.Values
				.Select(item => item.CreateSnapshot()).ToList().AsReadOnly();
			FileProcessRequest.Invoke(this, (snapshot, res));
		}

	}
}
