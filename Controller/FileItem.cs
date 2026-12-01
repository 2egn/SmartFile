using System.IO;

namespace SmartFile.Controller
{
	/// <summary>
	/// 단일 파일 커스텀 클래스
	/// </summary>
	/// <remarks>
	/// <code><see cref="FilePath"/> = 파일의 절대 경로 </code>
	/// <code><see cref="FileName"/> = 파일의 이름</code>
	/// <code><see cref="FileExtension"/> = 파일의 확장자</code>
	/// <code><see cref="FileSize"/> = 파일의 크기</code>
	/// </remarks>
	internal class FileItem
	{
		public FileItem(string path)
		{
			UpdateFile(path);
		}

		public string FilePath { get; private set; }
		public string FileName { get; private set; }
		public string FileExtension { get; private set; }
		public long FileSize { get; private set; }

		public void UpdateFile(string path)
		{
			var info = new FileInfo(path);
			string fullPath = info.FullName;
			string name = info.Name;
			string extension = info.Extension;
			long size = info.Length;

			FilePath = fullPath;
			FileName = name;
			FileExtension = extension;
			FileSize = size;
		}
	}
}
