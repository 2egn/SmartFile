using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFile
{
	/// <summary>
	/// 단일 파일 커스텀 클래스
	/// </summary>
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
