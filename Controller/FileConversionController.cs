using System;
using System.Collections.Generic;

namespace SmartFile.Controller
{
	/// <summary>출력 형식에 맞는 변환기로 전달. 화면의 진행/결과 흐름은 공통으로 유지</summary>
	internal class FileConversionController
	{
		/// <summary>출력 형식에 따라 표 데이터 변환기 또는 이미지 변환기로 요청 전달</summary>
		internal List<ImageConvertResult> ConvertFiles(IReadOnlyList<FileItem> files, string extension,
			string outputDirectory, IProgress<(int completed, int total)> progress = null,
			IProgress<ImageConvertResult> fileProgress = null, TextConversionOptions textOptions = null)
		{
			extension = (extension ?? "").TrimStart('.').ToLowerInvariant();
			if (extension == "csv" || extension == "tsv" || extension == "xlsx" || extension == "txt")
				return new DelimitedTextConverter().ConvertFiles(files, extension, outputDirectory, textOptions, progress, fileProgress);
			return new ImageFileConverter().ConvertFiles(files, extension, outputDirectory, progress, fileProgress);
		}
	}
}
