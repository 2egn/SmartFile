using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartFile.Controller;

namespace SmartFile.Views
{
	/// <summary>현재 작업의 진행률과 파일별 성공/실패 결과를 표시하는 화면</summary>
	public partial class Result : UserControl
	{
		private readonly List<ImageResultItem> results = new List<ImageResultItem>();
		private bool isProcessing;
		private string outputDirectory;
		private bool isCompression;
		/// <summary>작업 결과 화면 초기화</summary>
		public Result() => InitializeComponent();

		/// <summary>새 작업을 시작할 때만 목록 초기화. 화면에 다시 들어올 때는 기존 결과 유지</summary>
		internal void StartProcessing(IReadOnlyList<FileItem> files, string extension, string outputDirectory)
		{
			isCompression = false;
			results.Clear();
			foreach (var file in files) results.Add(new ImageResultItem(file.FilePath));
			isProcessing = true;
			if (results.Count > 0) results[0].Status = "처리 중";
			OperationText.Text = "파일 변환 → ." + extension;
			this.outputDirectory = outputDirectory;
			OutputPathText.Text = outputDirectory;
			OutputPathText.ToolTip = outputDirectory;
			updateView();
		}

		/// <summary>압축 비교에서 준비한 목록으로 결과 화면 초기화. ZIP은 하나의 결과로 표시</summary>
		internal void StartCompression(CompressionBatch batch, string outputDirectory)
		{
			results.Clear();
			foreach (var item in batch.Items)
				results.Add(new ImageResultItem(item.InputPath, item.FileName) { BeforeSize = item.BeforeSize });
			isCompression = true;
			isProcessing = true;
			if (results.Count > 0) results[0].Status = "처리 중";
			OperationText.Text = batch.Mode == CompressionMode.Zip ? "ZIP으로 묶기" : "이미지 용량 줄이기 · JPG/JPEG";
			this.outputDirectory = outputDirectory;
			OutputPathText.Text = outputDirectory;
			OutputPathText.ToolTip = outputDirectory;
			updateView();
		}

		/// <summary>파일 한 개가 끝날 때 상태 반영. 완료 후 도착한 중복 알림은 무시</summary>
		internal void UpdateResult(ImageConvertResult result)
		{
			var item = results.FirstOrDefault(x => string.Equals(x.InputPath, result.InputPath, StringComparison.OrdinalIgnoreCase));
			if (item == null || item.IsCompleted) return;
			item.Status = result.IsSuccess ? "성공" : "실패";
			item.OutputPath = result.OutputPath;
			item.ErrorMessage = result.ErrorMessage;
			item.WarningMessage = result.WarningMessage;
			item.BeforeSize = result.BeforeSize ?? item.BeforeSize;
			item.AfterSize = result.AfterSize;
			var next = results.FirstOrDefault(x => !x.IsCompleted);
			if (isProcessing && next != null) next.Status = "처리 중";
			updateView();
		}

		/// <summary>마지막 알림이 UI에 도착하기 전에도 최종 결과가 빠짐없이 표시되도록 반영</summary>
		internal void CompleteProcessing(IReadOnlyList<ImageConvertResult> completedResults)
		{
			isProcessing = false;
			foreach (var result in completedResults) UpdateResult(result);
			updateView();
		}

		/// <summary>작업 전체 오류는 아직 처리되지 않은 항목에 표시</summary>
		internal void FailProcessing(string message)
		{
			isProcessing = false;
			foreach (var item in results.Where(x => !x.IsCompleted))
			{
				item.Status = "실패";
				item.ErrorMessage = message;
			}
			updateView();
		}

		/// <summary>결과 저장 폴더를 파일 탐색기로 열기</summary>
		private void OpenOutputFolderBtn_Click(object sender, RoutedEventArgs e)
		{
			if (!Directory.Exists(outputDirectory))
			{
				MessageBox.Show("저장 폴더를 찾을 수 없습니다.");
				return;
			}
			try
			{
				Process.Start(new ProcessStartInfo(outputDirectory) { UseShellExecute = true });
			}
			catch (Win32Exception)
			{
				MessageBox.Show("저장 폴더를 열 수 없습니다. 폴더 경로와 접근 권한을 확인해주세요.");
			}
		}
		/// <summary>진행률, 성공 및 실패 목록과 압축 용량 요약 갱신</summary>
		internal void updateView()
		{
			bool hasResults = results.Count > 0;
			EmptyResultText.Visibility = hasResults ? Visibility.Collapsed : Visibility.Visible;
			ResultContentGrid.Visibility = hasResults ? Visibility.Visible : Visibility.Collapsed;
			int successCount = results.Count(x => x.Status == "성공");
			var failed = results.Where(x => x.Status == "실패").ToList();
			int completedCount = successCount + failed.Count;
			ResultProgressBar.Maximum = Math.Max(1, results.Count);
			ResultProgressBar.Value = completedCount;
			ProgressText.Text = (isProcessing ? (isCompression ? "저장 중: " : "변환 중: ") : "작업 완료: ") + completedCount + " / " + results.Count;
			SummaryText.Text = "성공 " + successCount + "  /  실패 " + failed.Count;
			int warningCount = results.Count(x => !string.IsNullOrEmpty(x.WarningMessage));
			if (warningCount > 0) SummaryText.Text += "  /  주의 " + warningCount;
			SizeSummaryText.Visibility = isCompression ? Visibility.Visible : Visibility.Collapsed;
			var successful = results.Where(x => x.Status == "성공" && x.BeforeSize.HasValue && x.AfterSize.HasValue).ToList();
			SizeSummaryText.Text = successful.Count == 0 ? "저장 완료 후 용량 변화를 표시합니다."
				: "저장 성공한 결과 기준 · " + FileCompressor.CompareSizes(successful.Sum(x => x.BeforeSize.Value), successful.Sum(x => x.AfterSize.Value));
			ResultItemsControl.ItemsSource = null;
			ResultItemsControl.ItemsSource = results.ToList();
			FailedItemsControl.ItemsSource = null;
			FailedItemsControl.ItemsSource = failed;
			FailedFilesTitle.Text = "실패한 파일 (" + failed.Count + ")";
			FailedFilesPanel.Visibility = failed.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
		}
	}

	/// <summary>작업 결과 화면의 표시 항목. 화면 갱신은 코드 비하인드에서 처리</summary>
	internal class ImageResultItem
	{
		/// <summary>입력 파일의 표시 이름과 초기 대기 상태 설정</summary>
		internal ImageResultItem(string inputPath, string fileName = null) { InputPath = inputPath; FileName = fileName ?? Path.GetFileName(inputPath); Status = "대기"; }
		public string InputPath { get; private set; }
		public string FileName { get; private set; }
		public string Status { get; set; }
		public string OutputPath { get; set; }
		public string OutputFileName => OutputPath == null ? "" : "→ " + Path.GetFileName(OutputPath);
		public string ErrorMessage { get; set; }
		public string WarningMessage { get; set; }
		public long? BeforeSize { get; set; }
		public long? AfterSize { get; set; }
		public string SizeText => BeforeSize.HasValue && AfterSize.HasValue ? FileCompressor.CompareSizes(BeforeSize.Value, AfterSize.Value) : "";
		public bool IsCompleted => Status == "성공" || Status == "실패";
	}
}
