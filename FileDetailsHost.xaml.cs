using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Humanizer;
using SmartFile.Controller;

namespace SmartFile
{
	/// <summary>파일을 선택하면 내용을 채우는 공통 상세 패널. 화면 오른쪽에 항상 표시</summary>
	public partial class FileDetailsHost : UserControl
	{
		private List<FileItem> files = new List<FileItem>();
		internal FileItem SelectedFile { get; private set; }

		/// <summary>상세 패널 초기화 후 파일 선택 안내 표시</summary>
		public FileDetailsHost()
		{
			InitializeComponent();
			updateDetails();
		}

		/// <summary>선택한 경로가 새 목록에 있으면 유지. 없으면 선택을 비우고 안내 표시</summary>
		internal void SetFiles(IEnumerable<FileItem> items)
		{
			files = items == null ? new List<FileItem>() : items.ToList();
			SelectedFile = SelectedFile == null ? null : files.FirstOrDefault(x => string.Equals(x.FilePath, SelectedFile.FilePath, StringComparison.OrdinalIgnoreCase));
			updateDetails();
		}

		/// <summary>목록에 있는 파일을 선택하거나 선택을 비운 뒤 상세정보 갱신</summary>
		internal void SelectFile(FileItem file)
		{
			if (file == null)
			{
				SelectedFile = null;
				updateDetails();
				return;
			}
			var selected = files.FirstOrDefault(x => string.Equals(x.FilePath, file.FilePath, StringComparison.OrdinalIgnoreCase));
			if (selected == null) return;
			SelectedFile = selected;
			updateDetails();
		}

		/// <summary>선택 파일의 기본 정보, 날짜와 이미지 크기 표시</summary>
		private void updateDetails()
		{
			PlaceholderText.Visibility = SelectedFile == null ? Visibility.Visible : Visibility.Collapsed;
			DetailsScrollViewer.Visibility = SelectedFile == null ? Visibility.Collapsed : Visibility.Visible;
			FileNameText.Text = SelectedFile?.FileName ?? "";
			PathText.Text = SelectedFile?.FilePath ?? "";
			PathText.ToolTip = SelectedFile?.FilePath;
			ExtensionText.Text = SelectedFile == null ? "" : string.IsNullOrEmpty(SelectedFile.FileExtension) ? "확장자 없음" : "." + SelectedFile.FileExtension;
			SizeText.Text = SelectedFile == null ? "" : SelectedFile.FileSize.Bytes().Humanize("0.##");
			CreatedText.Text = "—"; ModifiedText.Text = "—"; DimensionsText.Text = "";
			ImageInfoPanel.Visibility = Visibility.Collapsed;
			StatusText.Text = "";
			if (SelectedFile == null) return;
			try
			{
				var info = new FileInfo(SelectedFile.FilePath);
				if (!info.Exists) { StatusText.Text = "파일을 찾을 수 없거나 접근할 수 없습니다."; return; }
				SizeText.Text = info.Length.Bytes().Humanize("0.##") + " (" + info.Length.ToString("N0") + " 바이트)";
				CreatedText.Text = info.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
				ModifiedText.Text = info.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
				string[] imageTypes = { "png", "jpg", "jpeg", "bmp", "gif", "tif", "tiff", "ico", "webp" };
				if (!imageTypes.Contains(SelectedFile.FileExtension, StringComparer.OrdinalIgnoreCase)) return;
				using (var stream = new FileStream(info.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
				{
					// 헤더 정보만 읽고 픽셀 전체를 미리 불러오지 않음
					if (string.Equals(SelectedFile.FileExtension, "webp", StringComparison.OrdinalIgnoreCase))
					{
						var dimensions = ExtendedImageCodec.GetWebPDimensions(stream);
						DimensionsText.Text = dimensions.width + " × " + dimensions.height + " px";
					}
					else
					{
						var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
						DimensionsText.Text = decoder.Frames[0].PixelWidth + " × " + decoder.Frames[0].PixelHeight + " px";
					}
					ImageInfoPanel.Visibility = Visibility.Visible;
				}
			}
			catch (Exception ex) { StatusText.Text = "일부 상세정보를 읽지 못했습니다: " + ex.Message; }
		}
	}
}
