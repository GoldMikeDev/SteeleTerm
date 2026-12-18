using SteeleTerm.FileBrowser;
using SteeleTerm.Serial;
using SteeleTerm.SSH;
using SteeleTerm.ToolBox;
using SteeleTerm.AddonModules.Updater;
using System.Runtime.Versioning;
using System.Text;
[assembly: SupportedOSPlatform("windows")]
namespace SteeleTerm
{
	 class SteeleTerm
	{
		public static readonly Lock ConsoleLock = new();
		static readonly string[] availablePrimaryArgs = ["fileBrowser", "help", "serial", "ssh", "update"];
		static int Main(string[] args)
		{
			Console.InputEncoding = Encoding.UTF8;
			Console.OutputEncoding = Encoding.UTF8;
			var hasFileBrowser = args.Contains("fileBrowser", StringComparer.Ordinal);
			var hasHelp = args.Contains("help", StringComparer.Ordinal);
			var hasSerial = args.Contains("serial", StringComparer.Ordinal);
			var hasSSH = args.Contains("ssh", StringComparer.Ordinal);
			var hasUpdate = args.Contains("update", StringComparer.Ordinal);
			if (args.Length == 0 || !args.Any(arg => availablePrimaryArgs.Contains(arg))) { Console.WriteLine("Use 'SteeleTerm help' for usage guide"); return 1; }
			bool[] primaries = [hasFileBrowser, hasHelp, hasSerial, hasSSH, hasUpdate];
			if (primaries.Count(b => b) > 1)
			{
				Console.WriteLine("Only one primary arg allowed");
				Console.WriteLine("Use 'SteeleTerm help' for usage guide");
				return 1;
			}
			switch (true)
			{
				case true when hasFileBrowser:
					if (!ToolBoxHandshake.VerifyToolBoxHost()) return 1;
					SteeleTermFileBrowser.FileBrowser(Directory.GetCurrentDirectory(), true);
					return 0;
				case true when hasHelp:
						Console.WriteLine("""
						              
						              Commands:
						                  'SteeleTerm [primary]   [switches]'
						                        Prints "Use 'SteeleTerm help' for usage guide" prompt
						              
						              Primary args:
						                  '<command>  fileBrowser'
						                      Open SteeleTerm file browser

						                  '<command>  help'
						                      Print help list to console

						                  '<command>  serial'
						                      Open SteeleTerm in serial mode

						                  '<command>  ssh'
						                      Open SteeleTerm in ssh mode
						                      
						                  '<command>  update      [switches]'
						                      Check for and update SteeleTerm from NuGet or Source Code
						                      
						              Switches:
						                  '<command>  <update>    --local'
						                      Build and update from source
						              
						              """);
						return 0;
				case true when hasSerial:
					if (!ToolBoxHandshake.VerifyToolBoxHost()) return 1;
					SteeleTermSerial.Serial();
					return 0;
				case true when hasSSH:
					if (!ToolBoxHandshake.VerifyToolBoxHost()) return 1;
					SteeleTermSSH.SSH();
					return 0;
				case true when hasUpdate:
					if (!ToolBoxHandshake.VerifyToolBoxHost()) return 1;
					Update.TryHandleUpdateCommandTree(["SteeleTerm", "--update", "--forceUpdate"], "SteeleTerm", "SteeleTerm.csproj", out var updateExitCode);
					return updateExitCode;
			}
			return 1;
		}
		public static void Say(string prompt, string message) { Console.WriteLine($"{prompt}{message}"); }
		public static void ClearLine(int top)
		{
			int height;
			try { height = Console.BufferHeight; }
			catch { return; }
			if (height <= 0) return;
			if (top < 0) top = 0;
			if (top >= height) top = height - 1;
			int width;
			try { width = Console.BufferWidth; }
			catch { return; }
			width = Math.Max(1, width);
			try { Console.SetCursorPosition(0, top); Console.Write(new string(' ', Math.Max(0, width - 1))); Console.SetCursorPosition(0, top); }
			catch (ArgumentOutOfRangeException) { }
		}
		public static string? ReadToken(string prompt, string promptText, bool echo = true, bool printPrompt = true, bool commitNewlineOnEnter = false, Func<ConsoleKeyInfo, bool>? immediateKey = null, Action<ConsoleKeyInfo>? onImmediateKey = null, Func<bool>? echoEnabled = null)
		{
			int startTop;
			int startLeft;
			lock (ConsoleLock)
			{
				if (printPrompt) Console.Write($"{prompt}{promptText}");
				startTop = Console.CursorTop;
				startLeft = Console.CursorLeft;
			}
			var buf = new StringBuilder();
			var echoedCount = 0;
			var lastEcho = (echoEnabled?.Invoke() ?? echo);
			while (true)
			{
				var k = Console.ReadKey(true);
				var echoNow = (echoEnabled?.Invoke() ?? echo);
				if (lastEcho && !echoNow && echoedCount != 0)
				{
					lock (ConsoleLock)
					{
						for (var i = 0; i < echoedCount; i++)
						{
							var top = Console.CursorTop;
							var left = Console.CursorLeft;
							if (top < startTop || (top == startTop && left <= startLeft)) break;
							Console.Write("\b \b");
						}
					}
					echoedCount = 0;
				}
				lastEcho = echoNow;
				if (buf.Length == 0 && immediateKey != null && immediateKey(k)) { onImmediateKey?.Invoke(k); continue; }
				// ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
				switch (k.Key)
				{
					case ConsoleKey.Enter:
					{
						if (!commitNewlineOnEnter) return buf.Length == 0 ? null : buf.ToString();
						lock (ConsoleLock) { Console.WriteLine(); }
						return buf.Length == 0 ? null : buf.ToString();
					}
					case ConsoleKey.Backspace when buf.Length == 0:
						continue;
					case ConsoleKey.Backspace:
					{
						buf.Length--;
						if (echoNow && echoedCount != 0)
						{
							lock (ConsoleLock)
							{
								var top = Console.CursorTop;
								var left = Console.CursorLeft;
								if (top > startTop || (top == startTop && left > startLeft)) Console.Write("\b \b");
							}
							echoedCount--;
						}
						continue;
					}
					default:
						if (k.KeyChar == '\0') continue;
						if (char.IsControl(k.KeyChar)) continue;
						buf.Append(k.KeyChar);
						if (!echoNow) continue;
						lock (ConsoleLock) { Console.Write(k.KeyChar); }
						echoedCount++;
						break;
				}
			}
		}
	}
}