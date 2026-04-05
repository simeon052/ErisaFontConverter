using System.Text;
using ErisaFontConverter;

Console.OutputEncoding = Encoding.UTF8;

// EUC-JP エンコーディングを使うため、コードページプロバイダを登録
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

if (args.Length < 2)
{
    Console.WriteLine("恵梨沙フォント → MD_MAX72XX fontType_t 変換ツール");
    Console.WriteLine();
    Console.WriteLine("使い方:");
    Console.WriteLine("  ErisaFontConverter <入力FNTファイル> <出力Hファイル> [オプション]");
    Console.WriteLine();
    Console.WriteLine("オプション:");
    Console.WriteLine("  --range <カテゴリ>  変換対象カテゴリ（カンマ区切りで複数指定可）");
    Console.WriteLine("  --all              全文字を変換（デフォルト）");
    Console.WriteLine();
    Console.WriteLine("カテゴリ:");
    Console.WriteLine("  symbols    記号");
    Console.WriteLine("  digits     数字・英字");
    Console.WriteLine("  hiragana   ひらがな");
    Console.WriteLine("  katakana   カタカナ");
    Console.WriteLine("  greek      ギリシャ文字");
    Console.WriteLine("  cyrillic   キリル文字");
    Console.WriteLine("  lines      罫線");
    Console.WriteLine("  kanji1     第一水準漢字");
    Console.WriteLine("  kanji2     第二水準漢字");
    Console.WriteLine();
    Console.WriteLine("例:");
    Console.WriteLine("  ErisaFontConverter ELISA100.FNT elisa_font.h");
    Console.WriteLine("  ErisaFontConverter ELISA100.FNT elisa_kana.h --range hiragana,katakana");
    return 1;
}

string inputPath = args[0];
string outputPath = args[1];

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"エラー: ファイルが見つかりません: {inputPath}");
    return 1;
}

// 変換対象カテゴリの解析
HashSet<string>? categories = null;
for (int i = 2; i < args.Length; i++)
{
    if (args[i] == "--range" && i + 1 < args.Length)
    {
        categories = new HashSet<string>(args[i + 1].Split(','), StringComparer.OrdinalIgnoreCase);
        i++;
    }
}

try
{
    var converter = new ErisaConverter();
    converter.Convert(inputPath, outputPath, categories);
    Console.WriteLine($"変換完了: {outputPath}");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"エラー: {ex.Message}");
    return 1;
}
