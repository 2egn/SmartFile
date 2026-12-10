using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using SmartFile.Controller;

namespace SmartFile
{
	/// <summary>이미지/ZIP 방식에 따라 비교 화면을 전환하는 창</summary>
	public partial class CompressionPreviewWindow : Window
	{
		private readonly IReadOnlyList<FileItem> files;
		private readonly CompressionMode mode;
		private readonly int quality;
		private readonly string archiveName;
		private readonly string outputDirectory;
		private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
		private bool closed;
		private bool accepted;
		private int previewSequence;
		private bool started;
		internal CompressionBatch Batch { get; private set; }
		/// <summary>비교할 파일과 압축 옵션을 받아 창의 안내 내용 구성</summary>
		internal CompressionPreviewWindow(IReadOnlyList<FileItem> files, CompressionMode mode, int quality, string archiveName, string outputDirectory, bool keepOriginal = true)
		{
			this.files = files; this.mode = mode; this.quality = quality;
			this.archiveName = archiveName; this.outputDirectory = outputDirectory;
			InitializeComponent();
			TitleText.Text = mode == CompressionMode.Zip ? "ZIP 묶기 전후 비교" : "이미지 압축 전후 비교 · 품질 " + quality;
			OutputFolderText.Text = outputDirectory;
			OutputFolderText.ToolTip = outputDirectory;
			if (mode == CompressionMode.Jpeg)
			{
				SourcePolicyText.Visibility = Visibility.Visible;
				SourcePolicyText.Text = keepOriginal ? "원본 파일을 보관합니다."
					: "확인 후 저장하면, 저장에 성공한 이미지의 원본 파일을 삭제합니다.";
			}
		}

		/// <summary>압축 결과를 비동기로 준비하고 방식에 맞는 비교 화면 표시</summary>
		private async void Window_Loaded(object sender, RoutedEventArgs e)
		{
			if (started) return;
			started = true;
			try
			{
				var progress = new Progress<(int completed, int total)>(value =>
				{
					if (closed || Batch != null) return;
					PrepareProgressBar.IsIndeterminate = false;
					PrepareProgressBar.Maximum = value.total;
					PrepareProgressBar.Value = value.completed;
					StatusText.Text = "비교 자료 준비 중: " + value.completed + " / " + value.total;
				});
				var batch = await Task.Run(() => new FileCompressor().Prepare(files, mode, quality, archiveName, cancellation.Token, progress));
				if (closed) { batch.Dispose(); return; }
				Batch = batch;
				PrepareProgressBar.IsIndeterminate = false;
				PrepareProgressBar.Maximum = 1; PrepareProgressBar.Value = 1;
				var ready = Batch.Items.Where(x => x.IsReady).ToList();
				StatusText.Text = "저장할 결과: " + ready.Count + "개 · 실패: " + (Batch.Items.Count - ready.Count) + "개. 확인 후 저장해주세요.";
				SaveBtn.IsEnabled = ready.Count > 0;
				if (mode == CompressionMode.Jpeg)
				{
					ImageCompareGrid.Visibility = Visibility.Visible;
					ImageListBox.ItemsSource = Batch.Items;
					ImageListBox.SelectedIndex = 0;
				}
				else
				{
					var item = Batch.Items[0];
					ZipCompareGrid.Visibility = Visibility.Visible;
					ZipBeforeText.Text = "Before · " + files.Count + "개 파일 · " + FileCompressor.FormatSize(item.BeforeSize);
					ZipFileListBox.ItemsSource = item.IsReady ? item.EntryNames : files.Select(x => x.FileName).ToList();
					ZipNameText.Text = item.OutputName;
					ZipAfterText.Text = item.Description;
				}
			}
			catch (OperationCanceledException) { }
			catch (Exception ex)
			{
				if (!closed) { PrepareProgressBar.IsIndeterminate = false; StatusText.Text = "비교 자료를 준비하지 못했습니다: " + ex.Message; }
			}
		}

		/// <summary>선택한 파일의 원본과 압축본 미리보기 표시</summary>
		private async void ImageListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			int sequence = ++previewSequence;
			BeforeImage.Source = null; AfterImage.Source = null;
			if (!(ImageListBox.SelectedItem is CompressionItem item)) return;
			BeforeText.Text = "Before · " + FileCompressor.FormatSize(item.BeforeSize);
			AfterText.Text = "After · " + FileCompressor.FormatSize(item.AfterSize);
			ImageDescriptionText.Text = item.Description;
			if (!item.IsReady) return;
			try
			{
				var images = await Task.Run(() => new[] { ReadImage(item.OriginalPath), ReadImage(item.TempPath) });
				if (closed || sequence != previewSequence) return;
				BeforeImage.Source = images[0]; AfterImage.Source = images[1];
			}
			catch (Exception ex)
			{
				if (!closed && sequence == previewSequence) ImageDescriptionText.Text = "이미지 미리보기를 표시하지 못했습니다: " + ex.Message;
			}
		}

		/// <summary>미리보기 이미지를 메모리에 읽고 다른 스레드에서도 사용할 수 있게 고정</summary>
		private BitmapImage ReadImage(string path)
		{
			using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
			{
				var image = new BitmapImage();
				image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad;
				image.DecodePixelWidth = 1200; image.StreamSource = stream; image.EndInit();
				image.Freeze();
				return image;
			}
		}

		/// <summary>저장 가능한 결과와 폴더 확인 후 MainWindow에 저장 진행 알림</summary>
		private void SaveBtn_Click(object sender, RoutedEventArgs e)
		{
			if (Batch == null || !Batch.Items.Any(x => x.IsReady)) return;
			if (!Directory.Exists(outputDirectory)) { MessageBox.Show("저장 폴더를 찾을 수 없습니다. 폴더를 다시 선택해주세요."); return; }
			accepted = true;
			DialogResult = true;
		}

		/// <summary>준비 작업 취소. 저장을 선택하지 않은 경우 임시 결과 정리</summary>
		private void Window_Closed(object sender, EventArgs e)
		{
			closed = true;
			cancellation.Cancel();
			BeforeImage.Source = null; AfterImage.Source = null;
			if (!accepted) Batch?.Dispose();
			// 준비 중 닫힌 경우에는 완료 콜백에서 임시 결과를 정리
		}
	}
}
