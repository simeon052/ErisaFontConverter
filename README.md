# ErisaFontConverter

恵梨沙フォント（`ELISA100.FNT`）を Arduino の [MD_MAX72XX](https://github.com/MajicDesigns/MD_MAX72XX) ライブラリ用フォント形式（`fontType_t` / Version 2）に変換するコンソールツールです。

## 概要

- **入力**: 恵梨沙フォントのバイナリファイル（`ELISA100.FNT`）
- **出力**: Arduino 用 C ヘッダファイル（`.h`）
- **フォント形式**: MD_MAX72XX Version 2 フォーマット
- **文字コード**: Unicode コードポイント（JIS → EUC-JP 経由で変換）
- **収録文字**: 6,877文字（JIS X 0208 第一・第二水準 + 記号・かな等）

## 必要なもの

- .NET 8 以上
- 恵梨沙フォント `ELISA100.FNT`（[Vectorよりダウンロード](https://www.vector.co.jp/soft/data/writing/se013782.html)）

## ビルド

```bash
dotnet build -c Release
```

## 使い方

```
ErisaFontConverter <入力FNTファイル> <出力Hファイル> [オプション]
```

### オプション

| オプション | 説明 |
|---|---|
| `--range <カテゴリ>` | 変換対象カテゴリ（カンマ区切りで複数指定可） |
| `--all` | 全文字変換（デフォルト） |

### カテゴリ一覧

| カテゴリ | 内容 |
|---|---|
| `symbols` | 記号・罫線以外の特殊文字 |
| `digits` | 数字・英字（全角） |
| `hiragana` | ひらがな（U+3041〜U+3073） |
| `katakana` | カタカナ（U+30A1〜U+30F6） |
| `greek` | ギリシャ文字 |
| `cyrillic` | キリル文字 |
| `lines` | 罫線 |
| `kanji1` | 第一水準漢字 |
| `kanji2` | 第二水準漢字 |

### 使用例

```bash
# 全文字変換
ErisaFontConverter ELISA100.FNT elisa_font.h

# ひらがな・カタカナのみ
ErisaFontConverter ELISA100.FNT elisa_kana.h --range hiragana,katakana

# 記号・数字・英字のみ
ErisaFontConverter ELISA100.FNT elisa_ascii.h --range symbols,digits
```

## Arduino での使い方

```cpp
#include <MD_MAX72xx.h>
#include "elisa_kana.h"

MD_MAX72XX mx(MD_MAX72XX::FC16_HW, DATA_PIN, CLK_PIN, CS_PIN, MAX_DEVICES);

void setup() {
    mx.begin();
    mx.setFont(elisa_kana);  // フォントを設定
}
```

## フォーマット詳細

### 恵梨沙フォント（ELISA100.FNT）
- 8×8 ドットビットマップ、JIS X 0208 コード順
- 1文字 = 8バイト（各バイトが1行、MSB = 左端列）

### MD_MAX72XX Version 2
```
ヘッダ (7バイト):
  'F'  バージョン(2)  firstH  firstL  lastH  lastL  height(8)

文字データ (繰り返し):
  width(8)  col0  col1  col2  col3  col4  col5  col6  col7

列データのビット配置: bit7 = 下端(row7), bit0 = 上端(row0)
```
