using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartFile.Controller
{
	public class ConversionFormats
	{
		private readonly Dictionary<string, string[]> dict = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
		{
			{"png", new[] {"jpg","bmp"} },
			{"jpg", new[] {"png", "bmp" } },
			{"jpeg", new[] {"png", "bmp" } },
			{"bmp", new[] {"png", "jpg" } }
		};
		
		public string[] this[string extension]{
			get {
				return dict.TryGetValue(extension, out string[] val) ? val : Array.Empty<string>();
			}
		}
	}
}
