using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media.Imaging;
using ImageMagick;

namespace SmartFile.Controller
{
	/// <summary>WPF 기본 코덱 외의 이미지 형식 처리. 현재는 동적 이미지를 제외 정지한 WebP만 연결</summary>
	internal static class ExtendedImageCodec
	{
		/// <summary>정지 WebP를 읽어 WPF에서 사용할 이미지 프레임으로 반환</summary>
		internal static BitmapFrame ReadWebP(Stream stream)
		{
			ReadWebPInformation(stream);
			stream.Position = 0;
			using (var image = new MagickImage(stream, MagickFormat.WebP))
			using (var png = new MemoryStream())
			{
				image.Write(png, MagickFormat.Png);
				png.Position = 0;
				// 스트림을 닫은 뒤에도 WPF 변환 코드에서 사용할 수 있도록 메모리에 읽기
				return new PngBitmapDecoder(png, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
			}
		}

		/// <summary>WPF 이미지를 품질 90의 WebP 형식으로 출력</summary>
		internal static void WriteWebP(BitmapSource source, Stream output)
		{
			using (var png = new MemoryStream())
			{
				var encoder = new PngBitmapEncoder();
				encoder.Frames.Add(BitmapFrame.Create(source));
				encoder.Save(png); png.Position = 0;
				using (var image = new MagickImage(png, MagickFormat.Png))
				{
					image.Quality = 90;
					image.Write(output, MagickFormat.WebP);
				}
			}
		}

		/// <summary>WebP 헤더에서 이미지의 가로와 세로 크기 조회</summary>
		internal static (int width, int height) GetWebPDimensions(Stream stream)
		{
			var info = ReadWebPInformation(stream);
			return (checked((int)info.Width), checked((int)info.Height));
		}

		/// <summary>실제 WebP 형식인지 검사하고 움직이는 이미지는 제외</summary>
		private static IMagickImageInfo ReadWebPInformation(Stream stream)
		{
			stream.Position = 0;
			byte[] header;
			using (var reader = new BinaryReader(stream, Encoding.ASCII, true)) header = reader.ReadBytes(12);
			if (header.Length != 12 || Encoding.ASCII.GetString(header, 0, 4) != "RIFF" || Encoding.ASCII.GetString(header, 8, 4) != "WEBP")
				throw new NotSupportedException("실제 WebP 이미지가 아닙니다.");
			stream.Position = 0;
			// 두 프레임까지만 헤더를 확인하고 움직이는 이미지는 변환 대상에서 제외
			var settings = new MagickReadSettings() { Format = MagickFormat.WebP, FrameCount = 2 };
			var frames = MagickImageInfo.ReadCollection(stream, settings).Take(2).ToArray();
			if (frames.Length != 1) throw new NotSupportedException("움직이는 WebP는 현재 지원하지 않습니다. 정지 이미지를 선택해주세요.");
			if (frames[0].Format != MagickFormat.WebP) throw new NotSupportedException("실제 WebP 이미지가 아닙니다.");
			return frames[0];
		}
	}
}
