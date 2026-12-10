using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace SmartFile.Controller
{
	/// <summary>사용자 프리셋을 로컬 XML에 저장. 저장 성공 후에만 메모리 목록 교체</summary>
	internal class PresetController
	{
		private readonly string storagePath;
		private List<FilePreset> presets = new List<FilePreset>();
		internal IReadOnlyList<FilePreset> Presets => presets.Select(x => x.CreateSnapshot()).ToList().AsReadOnly();
		internal string LoadError { get; private set; }

		/// <summary>저장 경로 설정 후 기존 프리셋 목록 불러오기</summary>
		internal PresetController(string path = null)
		{
			storagePath = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartFile", "presets.xml");
			Load();
		}

		/// <summary>XML 파일에서 프리셋 목록을 읽고 저장된 값 검사</summary>
		internal void Load()
		{
			try
			{
				var loaded = new List<FilePreset>();
				if (File.Exists(storagePath))
				{
					using (var reader = XmlReader.Create(storagePath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
						loaded = (List<FilePreset>)new XmlSerializer(typeof(List<FilePreset>)).Deserialize(reader);
					foreach (var preset in loaded) Validate(preset);
					if (loaded.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1) || loaded.GroupBy(x => x.Id).Any(g => g.Count() > 1))
						throw new InvalidDataException("중복된 이름 또는 식별자가 있습니다.");
				}
				presets = loaded; LoadError = null;
			}
			catch (Exception ex) { LoadError = "프리셋을 읽지 못했습니다. 기존 저장 파일은 유지됩니다. " + ex.Message; }
		}

		/// <summary>같은 이름의 프리셋 존재 여부 확인. 대소문자는 구분 안함</summary>
		internal bool ContainsName(string name) => presets.Any(x => string.Equals(x.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));

		/// <summary>프리셋 추가 또는 덮어쓰기. 파일 저장 성공 후 목록 갱신</summary>
		internal void Save(FilePreset preset, bool overwrite = false)
		{
			if (LoadError != null) throw new InvalidOperationException(LoadError);
			var item = preset.CreateSnapshot(); Validate(item);
			var next = presets.Select(x => x.CreateSnapshot()).ToList();
			int index = next.FindIndex(x => string.Equals(x.Name, item.Name, StringComparison.OrdinalIgnoreCase));
			if (index >= 0)
			{
				if (!overwrite) throw new InvalidOperationException("같은 이름의 프리셋이 있습니다.");
				item.Id = next[index].Id; next[index] = item;
			}
			else { item.Id = Guid.NewGuid(); next.Add(item); }
			Persist(next); presets = next;
		}

		/// <summary>전달받은 ID의 프리셋을 목록과 저장 파일에서 제거</summary>
		internal void Delete(Guid id)
		{
			if (LoadError != null) throw new InvalidOperationException(LoadError);
			var next = presets.Where(x => x.Id != id).Select(x => x.CreateSnapshot()).ToList();
			if (next.Count == presets.Count) return;
			Persist(next); presets = next;
		}

		private void Persist(List<FilePreset> items) //XML 파일로 저장
		{
			string path = Path.GetFullPath(storagePath);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
					new XmlSerializer(typeof(List<FilePreset>)).Serialize(stream, items);
				if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
			}
			finally { if (File.Exists(temporary)) File.Delete(temporary); }
		}

		private void Validate(FilePreset item) //프리셋 유효성 검사 하는 메서드
		{
			if (item == null) throw new InvalidDataException("빈 프리셋입니다.");
			item.Name = item.Name?.Trim();
			if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 50) throw new InvalidDataException("프리셋 이름은 1~50자로 입력해주세요.");
			if (!Enum.IsDefined(typeof(FilePresetKind), item.Kind)) throw new InvalidDataException("지원하지 않는 프리셋 종류입니다.");
			if (item.Kind == FilePresetKind.Convert)
			{
				item.InputExtension = (item.InputExtension ?? "").TrimStart('.').ToLowerInvariant();
				item.OutputExtension = (item.OutputExtension ?? "").TrimStart('.').ToLowerInvariant();
				if (!new ConversionFormats()[item.InputExtension].Contains(item.OutputExtension)) throw new InvalidDataException("지원하지 않는 변환 형식입니다.");
			}
			if (item.TextDelimiter != '\t' && item.TextDelimiter != ',' && item.TextDelimiter != ';' && item.TextDelimiter != '|') throw new InvalidDataException("지원하지 않는 TXT 구분자입니다.");
			if (item.WorksheetNumber < 1 || item.Quality < 1 || item.Quality > 100) throw new InvalidDataException("시트 번호 또는 압축 품질이 올바르지 않습니다.");
			if (item.Kind == FilePresetKind.Zip && (string.IsNullOrWhiteSpace(item.ArchiveName) || item.ArchiveName == "." || item.ArchiveName == ".." || item.ArchiveName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) throw new InvalidDataException("ZIP 이름이 올바르지 않습니다.");
			item.OutputDirectory = Path.GetFullPath(item.OutputDirectory ?? "");
			item.CreateTextOptions(); // 저장된 인코딩이 지원되는지도 확인
		}
	}
}
