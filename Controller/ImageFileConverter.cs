using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SmartFile.Controller
{
	/// <summary>WPF 코덱과 확장 코덱을 사용해 PNG, JPEG, BMP, 정지 WebP를 변환하는 클래스</summary>
	internal class ImageFileConverter
	{
		/// <summary>파일별로 변환하고 성공 경로 혹은 오류를 반환. 한 파일이 실패해도 다음 파일은 처리</summary>
		internal List<ImageConvertResult> ConvertFiles(IReadOnlyList<FileItem> files, string extension,
			string outputDirectory, IProgress<(int completed, int total)> progress = null, IProgress<ImageConvertResult> fileProgress = null)
		{
			if (files == null) throw new ArgumentNullException(nameof(files));
			extension = (extension ?? "").TrimStart('.').ToLowerInvariant();
			if (extension != "png" && extension != "jpg" && extension != "bmp" && extension != "webp")
				throw new ArgumentException("지원하지 않는 출력 형식입니다.", nameof(extension));
			if (!Directory.Exists(outputDirectory))
				throw new DirectoryNotFoundException("출력 폴더를 찾을 수 없습니다.");

			var results = new List<ImageConvertResult>();
			ConversionFormats formats = new ConversionFormats();
			foreach (var file in files)
			{
				try
				{
					if (!formats[file.FileExtension].Contains(extension))
						throw new NotSupportedException("지원하지 않는 이미지 변환 조합입니다.");

					BitmapFrame frame;
					using (FileStream stream = new FileStream(file.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
					{
						if (string.Equals(file.FileExtension, "webp", StringComparison.OrdinalIgnoreCase)) frame = ExtendedImageCodec.ReadWebP(stream);
						else
						{
							var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
							if (!(decoder is PngBitmapDecoder) && !(decoder is JpegBitmapDecoder) && !(decoder is BmpBitmapDecoder))
								throw new NotSupportedException("PNG, JPEG, BMP, 정지 WebP 이미지만 변환할 수 있습니다.");
							frame = decoder.Frames[0];
						}
					}


					// 인코딩 성공 후에만 파일을 생성해서 손상된 입력으로 빈 결과가 생기지 않게 처리
					using (MemoryStream encoded = new MemoryStream())
					{
						if (extension == "webp") ExtendedImageCodec.WriteWebP(frame, encoded);
						else EncodeNative(frame, extension, encoded);
						string outputPath = SaveFile(encoded, outputDirectory, Path.GetFileNameWithoutExtension(file.FileName), extension);
						results.Add(new ImageConvertResult(file.FilePath, outputPath, null));
					}
				}
				catch (Exception ex)
				{
					results.Add(new ImageConvertResult(file.FilePath, null, ex.Message));
				}
				fileProgress?.Report(results[results.Count - 1]);
				progress?.Report((results.Count, files.Count));
			}
			return results;
		}

		/// <summary>기존 WPF 이미지 변환 동작 유지. 투명도를 지원하지 않는 출력은 흰 배경과 합성</summary>
		private void EncodeNative(BitmapFrame frame, string extension, Stream encoded)
		{
			BitmapEncoder encoder;
			BitmapSource image = frame;
			if (extension == "png") encoder = new PngBitmapEncoder();
			else
			{
				// 투명도를 지원하지 않는 출력은 흰 배경과 합성. 픽셀 크기는 원본 유지
				DrawingVisual visual = new DrawingVisual();
				using (DrawingContext drawing = visual.RenderOpen())
				{
					Rect area = new Rect(0, 0, frame.PixelWidth, frame.PixelHeight);
					drawing.DrawRectangle(Brushes.White, null, area);
					drawing.DrawImage(frame, area);
				}
				RenderTargetBitmap rendered = new RenderTargetBitmap(frame.PixelWidth, frame.PixelHeight, 96, 96, PixelFormats.Pbgra32);
				rendered.Render(visual);
				image = new FormatConvertedBitmap(rendered, PixelFormats.Bgr24, null, 0);
				if (extension == "jpg") encoder = new JpegBitmapEncoder() { QualityLevel = 90 };
				else encoder = new BmpBitmapEncoder();
			}
			encoder.Frames.Add(BitmapFrame.Create(image));
			encoder.Save(encoded);
		}

		/// <summary>동일 이름은 번호를 붙여 저장. 기존 파일이나 원본은 덮어쓰지 않음</summary>
		internal static string SaveFile(MemoryStream encoded, string directory, string name, string extension)
		{
			for (int i = 0; ; i++)
			{
				string outputPath = Path.Combine(directory, name + (i == 0 ? "" : " (" + i + ")") + "." + extension);
				if (Directory.Exists(outputPath)) continue;
				FileStream output;
				try
				{
					output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
				}
				catch (IOException) when (File.Exists(outputPath)) { continue; }

				try
				{
					using (output)
					{
						encoded.Position = 0;
						encoded.CopyTo(output);
					}
					return outputPath;
				}
				catch
				{
					// 이번 호출에서 직접 생성한 불완전한 결과만 정리
					try { File.Delete(outputPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
					throw;
				}
			}
		}
	}

	/// <summary>이미지 한 파일의 변환 결과</summary>
	internal class ImageConvertResult
	{
		/// <summary>파일별 출력 경로, 실패 사유와 전후 용량 등 처리 결과 설정</summary>
		internal ImageConvertResult(string inputPath, string outputPath, string errorMessage, long? beforeSize = null, long? afterSize = null, string warningMessage = null)
		{
			InputPath = inputPath; OutputPath = outputPath; ErrorMessage = errorMessage;
			BeforeSize = beforeSize; AfterSize = afterSize; WarningMessage = warningMessage;
		}
		public string InputPath { get; private set; }
		public string OutputPath { get; private set; }
		public string ErrorMessage { get; private set; }
		public string WarningMessage { get; private set; }
		public long? BeforeSize { get; private set; }
		public long? AfterSize { get; private set; }
		public bool IsSuccess => OutputPath != null;
	}
}
