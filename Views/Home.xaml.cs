using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using SmartFile.Controller;
using Path = System.IO.Path;

namespace SmartFile.Views
{
	/// <summary>파일을 모아 처리 요청을 준비하는 홈 화면</summary>
	public partial class Home : UserControl
	{
		private const int MaxFileCount = 20;  // 최대 허용 파일 개수
		private readonly Dictionary<string, FileItem> pendingFiles =
			new Dictionary<string, FileItem>(StringComparer.OrdinalIgnoreCase);

		internal event EventHandler<IReadOnlyList<FileItem>> FileProcessRequest; // Home의 임시 파일 목록을 FileController로 전달하는 이벤트

		public Home()
		{
			InitializeComponent();
			updateView();
		}

		private void FileBtn_Click(object sender, RoutedEventArgs e)
		{
			var dialog = new OpenFileDialog
			{
				Multiselect = true,
				Filter = "모든 파일 (*.*)|*.*"
			};

			if (dialog.ShowDialog() == true)
				AddFiles(dialog.FileNames);
		}

		/// <summary>
		/// Home의 임시 파일 목록에 새 파일 추가
		/// 이미 존재하는 파일이 추가된 경우에는 기존 파일 교체 처리
		/// </summary>
		internal void AddFiles(IEnumerable<string> paths)
		{
			if (paths == null) return;

			var errors = new List<string>();
			bool limitReached = false;
			foreach (string path in paths)
			{
				try
				{
					string fullPath = Path.GetFullPath(path);
					if (!pendingFiles.ContainsKey(fullPath) && pendingFiles.Count >= MaxFileCount)
					{ // 최대 허용 개수 초과며 이미 존재하는 파일 갱신 하는 경우가 아니라면 최대 개수 초과 안내
						limitReached = true;
						continue;
					}

					// 파일 정보 읽기에 성공한 경우에만 기존 항목을 교체한다.
					var item = new FileItem(fullPath);
					pendingFiles[item.FilePath] = item;
				}
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException
					|| ex is ArgumentException || ex is NotSupportedException
					|| ex is System.Security.SecurityException)
				{
					errors.Add(path + ": " + ex.Message);
				}
			}

			updateView();
			if (limitReached)
				errors.Add("파일은 최대 " + MaxFileCount + "개까지 추가할 수 있습니다.");
			if (errors.Count > 0)
				MessageBox.Show(string.Join(Environment.NewLine, errors), "파일 추가 안내");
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
			fSizeLabel.DataContext = items.Sum(item => item.FileSize); // 이걸 dataContext로 보내는 이유는 컨버터를 거쳐서 출력되기 때문 
			fLimitLabel.Content = items.Count;
			StartBtn.IsEnabled = hasFiles; StartBtn.Background = StartBtn.IsEnabled ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Gray);
			FileBtn_Alt.IsEnabled = items.Count < MaxFileCount; fPlusIcon.Foreground = FileBtn_Alt.IsEnabled ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Gray);
			ResetBtn.IsEnabled = hasFiles; ResetIcon.Foreground = ResetBtn.IsEnabled ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Colors.Gray);
			fLimitGradient.EndPoint = new Point(100-(100 * items.Count / MaxFileCount),0); // 남은 공간 비율을 0~100으로 계산해서 그라데이션 브러쉬에 전달
		}

		private void DeleteFile_Click(object sender, RoutedEventArgs e)
		{
			var button = sender as Button;
			var item = button == null ? null : button.DataContext as FileItem;
			if (item == null) return;

			pendingFiles.Remove(item.FilePath);
			updateView();
		}

		private void StartBtn_Click(object sender, RoutedEventArgs e)
		{
			if (pendingFiles.Count == 0) return;

			// 컬렉션과 항목 모두 복사하여 이후 Home 편집이 요청에 영향을 주지 않게 한다.
			IReadOnlyList<FileItem> snapshot = pendingFiles.Values
				.Select(item => item.CreateSnapshot()).ToList().AsReadOnly();
			FileProcessRequest?.Invoke(this, snapshot);
		}

		private void ResetBtn_Click(object sender, RoutedEventArgs e)
		{
			pendingFiles.Clear();
			updateView();
		}

		/// <summary>
		/// 파일을 드래그해서 영역 위에 올린 상태일 때 발생하는 이벤트
		/// </summary>
		private void fileDropContainer_DragOver(object sender, DragEventArgs e)
		{
			e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
				&& (e.AllowedEffects & DragDropEffects.Copy) != 0
				? DragDropEffects.Copy : DragDropEffects.None;
			dragHighlight.Fill = e.Effects == DragDropEffects.Copy
				? new SolidColorBrush(Color.FromArgb(40, 150, 150, 150)) : Brushes.Transparent;
			e.Handled = true; // 내부 컨트롤이 드롭 가능 표시를 덮어쓰지 않게 처리
		}
		
		/// <summary>
		/// DragOver 이벤트 후 파일을 해당 영역에 놓을 때 발생하는 이벤트
		/// </summary>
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

			e.Effects = DragDropEffects.Copy;
			AddFiles(paths);
		}

		/// <summary>
		/// 드래그 나갈 때 발생
		/// </summary>
		private void fileDropContainer_DragLeave(object sender, DragEventArgs e)
		{
			// 자식 컨트롤 사이의 이동으로 발생한 DragLeave는 무시
			Point position = e.GetPosition(fileDragContainer);
			if (position.X >= 0 && position.X < fileDragContainer.ActualWidth
				&& position.Y >= 0 && position.Y < fileDragContainer.ActualHeight) return;


			dragHighlight.Fill = Brushes.Transparent;
		}

	}
}
