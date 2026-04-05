using System.Text;

namespace ErisaFontConverter;

/// <summary>
/// 恵梨沙フォント（ELISA100.FNT）を MD_MAX72XX fontType_t 形式に変換するクラス。
///
/// 恵梨沙FNTフォーマット:
///   JISコード順（特定範囲のみ収録）に文字が並んでいる。
///   1文字 = 8バイト。各バイトが1行（MSB=左端の列0、LSB=右端の列7）。
///
/// MD_MAX72XX Version 2 フォーマット:
///   ヘッダ: 'F', 2, firstH, firstL, lastH, lastL, height(8)
///   文字データ: [列数(8), 列0, 列1, ..., 列7] × 文字数
///   各列バイト: bit7=下端(row7), bit0=上端(row0)
/// </summary>
public class ErisaConverter
{
    // 恵梨沙フォントに収録されているJISコード範囲（JIS X 0208、2バイトJISコード）
    private static readonly (int Start, int End, string Category)[] JisRanges =
    [
        (0x2121, 0x222E, "symbols"),
        (0x223A, 0x2241, "symbols"),
        (0x224A, 0x2250, "symbols"),
        (0x225C, 0x226A, "symbols"),
        (0x2272, 0x2279, "symbols"),
        (0x227E, 0x227E, "symbols"),
        (0x2330, 0x2339, "digits"),
        (0x2341, 0x235A, "digits"),
        (0x2361, 0x237A, "digits"),
        (0x2421, 0x2473, "hiragana"),
        (0x2521, 0x2576, "katakana"),
        (0x2621, 0x2638, "greek"),
        (0x2641, 0x2658, "greek"),
        (0x2721, 0x2741, "cyrillic"),
        (0x2751, 0x2771, "cyrillic"),
        (0x2821, 0x2840, "lines"),
        (0x3021, 0x4F53, "kanji1"),
        (0x5021, 0x7426, "kanji2"),
    ];

    private readonly Encoding _eucJpEncoding;

    public ErisaConverter()
    {
        _eucJpEncoding = Encoding.GetEncoding("EUC-JP");
    }

    /// <summary>
    /// 恵梨沙FNTファイルをMD_MAX72XX fontType_t形式の .h ファイルに変換する。
    /// </summary>
    /// <param name="inputPath">ELISA100.FNT ファイルのパス</param>
    /// <param name="outputPath">出力 .h ファイルのパス</param>
    /// <param name="categories">変換対象カテゴリ（null = 全文字）</param>
    public void Convert(string inputPath, string outputPath, HashSet<string>? categories)
    {
        byte[] fntData = File.ReadAllBytes(inputPath);
        var glyphs = ReadGlyphs(fntData, categories);

        if (glyphs.Count == 0)
        {
            throw new InvalidOperationException("変換対象の文字が見つかりませんでした。カテゴリ指定を確認してください。");
        }

        // Unicodeコードポイントでソートし、最初と最後を取得
        var sorted = glyphs.OrderBy(g => g.UnicodeCodepoint).ToList();
        uint firstCode = sorted.First().UnicodeCodepoint;
        uint lastCode = sorted.Last().UnicodeCodepoint;

        Console.WriteLine($"変換文字数: {sorted.Count}");
        Console.WriteLine($"コードポイント範囲: U+{firstCode:X4} ～ U+{lastCode:X4}");

        WriteHeaderFile(outputPath, sorted, firstCode, lastCode);
    }

    /// <summary>
    /// FNTバイナリからグリフデータを読み込む。
    /// JISコードをUnicodeに変換し、8x8ビットマップを列データに転置する。
    /// </summary>
    private List<GlyphData> ReadGlyphs(byte[] fntData, HashSet<string>? categories)
    {
        var glyphs = new List<GlyphData>();
        int fileOffset = 0;

        // JISコードを順番にイテレートし、収録範囲の文字を順次読み込む
        int jis = 0x2121;
        while (jis <= 0x7E7E)
        {
            // このJISコードが収録範囲内かチェック
            string? rangeCategory = GetCategory(jis);
            if (rangeCategory != null)
            {
                // カテゴリフィルタ適用
                bool include = categories == null || categories.Contains(rangeCategory);

                if (fileOffset + 8 > fntData.Length)
                    break;

                byte[] rows = fntData[fileOffset..(fileOffset + 8)];
                fileOffset += 8;

                if (include)
                {
                    uint? codepoint = JisToUnicode(jis);
                    if (codepoint.HasValue)
                    {
                        byte[] columns = TransposeToColumns(rows);
                        glyphs.Add(new GlyphData(codepoint.Value, jis, columns));
                    }
                }
            }

            // JISコードのインクリメント（下位バイトが0x7Eを超えたら上位バイトを進める）
            jis++;
            if ((jis & 0xFF) > 0x7E)
                jis += 0xA2;
        }

        return glyphs;
    }

    /// <summary>
    /// JISコードが収録範囲内ならそのカテゴリ名を返す。
    /// </summary>
    private static string? GetCategory(int jis)
    {
        foreach (var (start, end, category) in JisRanges)
        {
            if (jis >= start && jis <= end)
                return category;
        }
        return null;
    }

    /// <summary>
    /// 恵梨沙フォントの行データ（8行×8ビット）を
    /// MD_MAX72XXの列データ（8列×8ビット）に転置する。
    ///
    /// 入力 rows[r] のビット(7-c)  → 列c、行r のピクセル
    /// 出力 cols[c] のビットr      → 列c、行r のピクセル（bit7=row7=下端）
    /// </summary>
    private static byte[] TransposeToColumns(byte[] rows)
    {
        byte[] cols = new byte[8];
        for (int c = 0; c < 8; c++)
        {
            byte colByte = 0;
            for (int r = 0; r < 8; r++)
            {
                int pixel = (rows[r] >> (7 - c)) & 1;
                colByte |= (byte)(pixel << r); // bit r = row r (bit7=下端)
            }
            cols[c] = colByte;
        }
        return cols;
    }

    /// <summary>
    /// JISコード（JIS X 0208の2バイトコード）をUnicodeコードポイントに変換する。
    /// EUC-JPエンコーディング経由で変換（JISの各バイトに0x80を加算するとEUC-JP）。
    /// </summary>
    private uint? JisToUnicode(int jis)
    {
        try
        {
            byte high = (byte)((jis >> 8) | 0x80);
            byte low = (byte)((jis & 0xFF) | 0x80);
            string str = _eucJpEncoding.GetString([high, low]);
            if (str.Length == 1 && str[0] != '?')
                return str[0];
            // サロゲートペアの場合（補助文字）
            if (str.Length == 2 && char.IsHighSurrogate(str[0]))
                return (uint)char.ConvertToUtf32(str[0], str[1]);
        }
        catch
        {
            // 変換失敗は無視
        }
        return null;
    }

    /// <summary>
    /// MD_MAX72XX Version 2 フォーマットの .h ファイルを出力する。
    /// コードポイント範囲内の未収録文字は幅0（空グリフ）として挿入する。
    /// </summary>
    private static void WriteHeaderFile(
        string outputPath,
        List<GlyphData> sortedGlyphs,
        uint firstCode,
        uint lastCode)
    {
        string fontName = Path.GetFileNameWithoutExtension(outputPath)
            .Replace("-", "_").Replace(" ", "_");

        // グリフをコードポイントで引けるように辞書化
        var glyphMap = sortedGlyphs.ToDictionary(g => g.UnicodeCodepoint);

        using var writer = new StreamWriter(outputPath, false, new UTF8Encoding(false));

        writer.WriteLine("// 恵梨沙フォント (Elisa Font) - MD_MAX72XX fontType_t 形式");
        writer.WriteLine("// 変換ツール: ErisaFontConverter");
        writer.WriteLine("// フォーマット: MD_MAX72XX Version 2");
        writer.WriteLine("// 文字コード: Unicode コードポイント");
        writer.WriteLine($"// 収録文字数: {sortedGlyphs.Count}");
        writer.WriteLine($"// コードポイント範囲: U+{firstCode:X4} ～ U+{lastCode:X4}");
        writer.WriteLine();
        writer.WriteLine($"#ifndef {fontName.ToUpper()}_H");
        writer.WriteLine($"#define {fontName.ToUpper()}_H");
        writer.WriteLine();
        writer.WriteLine("#include <MD_MAX72xx.h>");
        writer.WriteLine();
        writer.WriteLine($"static const uint8_t PROGMEM {fontName}[] = {{");

        // Version 2 ヘッダ（7バイト）
        writer.WriteLine("  // --- ヘッダ ---");
        writer.WriteLine($"  'F',                    // シグネチャ");
        writer.WriteLine($"  2,                      // バージョン");
        writer.WriteLine($"  0x{(firstCode >> 8) & 0xFF:X2}, 0x{firstCode & 0xFF:X2},  // 最初の文字コード: U+{firstCode:X4}");
        writer.WriteLine($"  0x{(lastCode >> 8) & 0xFF:X2}, 0x{lastCode & 0xFF:X2},  // 最後の文字コード: U+{lastCode:X4}");
        writer.WriteLine($"  8,                      // 文字の高さ (px)");
        writer.WriteLine();
        writer.WriteLine("  // --- 文字データ [幅, 列0..列7] ---");

        // firstCode ～ lastCode の全コードポイントを出力
        // 収録していないコードポイントは幅0の空グリフとして出力
        for (uint cp = firstCode; cp <= lastCode; cp++)
        {
            if (glyphMap.TryGetValue(cp, out var glyph))
            {
                string colsHex = string.Join(", ", glyph.Columns.Select(b => $"0x{b:X2}"));
                writer.WriteLine($"  8, {colsHex},  // U+{cp:X4}");
            }
            else
            {
                // 空グリフ（幅0）
                writer.WriteLine($"  0,  // U+{cp:X4} (未収録)");
            }
        }

        writer.WriteLine("};");
        writer.WriteLine();
        writer.WriteLine($"#endif // {fontName.ToUpper()}_H");
    }
}

/// <summary>グリフデータ（Unicodeコードポイント、JISコード、列データ）</summary>
internal record GlyphData(uint UnicodeCodepoint, int JisCode, byte[] Columns);
