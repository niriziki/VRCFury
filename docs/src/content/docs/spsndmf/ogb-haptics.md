---
title: OGB Haptics（触覚アプリ連携）
sidebar:
  order: 9
---

OGB Haptics は、Plug / Socket の接触や挿入を、PC 上の OSC 触覚アプリ（OSCGoesBrrr など）に伝えるための仕組みです。触覚デバイスを使わないなら、この機能を切っても SPS の動作は変わりません。

## 設定の場所

**Tools → SPSNDMF → Settings → Enable SPS Haptics** で切り替えます。既定ではオンです。

これは Unity エディタ（PC）全体の設定で、アバターには保存されません。Socket / Plug のインスペクターにある **Enable OGB Haptics** はこの設定の表示だけで、そこからは変更できません。

同じ PC でビルドするすべてのアバターの、Socket と Plug の両方に効きます。

## オフにすると何が起こるか

ビルド時に、触覚アプリ向けの部品が作られなくなります。

作られなくなるものは、世代で数と名前が違います。

| | SPS2（1.1442.x まで） | SPS3（1.1551.0 以降） |
|---|---|---|
| Contact Receiver の数 | Plug あたり 8 個、Socket あたり 4〜11 個 | Plug あたり 3 個、Socket あたり 2〜5 個 |
| 値を出すパラメータ | `OGB/Pen/…`・`OGB/Orf/…` | `OGB/Plug/…`・`OGB/Socket/…` |
| 触覚アプリとやり取りするためのパラメータ | `OGB_ENABLED`・`VFH/Version/…` | `OGB/Enabled` |

Socket の数は、置き場所によって変わります（腰にある Socket で増えます）。

SPS3 では、オフにすると触覚アプリ向けに `OGB/HapticsDisabled` というパラメータが加わります。バージョンを知らせる `OGB/Version/…` は、オン / オフに関係なく付きます。

これらは自分の PC の触覚アプリとやり取りするためのものです。そのため、オフにしても見た目や動作は変わりません。

触覚アプリを起動していない間の扱いは、次のとおりです。

- **SPS2**: どの Receiver も、触覚アプリを起動している間しか有効になりません。
- **SPS3**: Plug の 3 個と、Socket の手や相手の接触を受ける Receiver（腰にある Socket の 0〜3 個）は、触覚アプリを起動している間しか有効になりません。Socket の深さを測る 2 個は、Socket がメニューで ON の間は有効です。

SPS3 の Plug の深さの値は、SPS 本体の Receiver（Socket の位置を受け取るもの）から出しています。この Receiver は変形に使うので、オフにしても残ります。同じく、Socket に Depth Animations か Plug Entry Radius Animations を設定している場合、深さを測る Receiver のうちそれらが使うもの（既定では 2 個とも）は、オフにしても残ります。

## オフにしても変わらないこと

- Plug の変形（SPS1 の点光源、SPS2 の画面マーカー、SPS3 の Contacts による位置の伝達）
- 位置ビーコン（Sender）。相手のアバターがこちらの Plug / Socket を検出する仕組みはそのまま残ります
- Depth Animations、Plug Entry Radius Animations（SPS3）、Socket のメニュー ON の間に実行するアクション（SPS2 までの Active Animation）
- メニューのトグルと Auto 選択

手で触れたときに反応する範囲（SPS2 までの Hand touch zone）も、どの世代でもオフにすると作られません。

**相手側には一切影響しません。** 自分の触覚デバイスへの出力が止まるだけで、相手の Socket / Plug の反応は変わりません。

## パフォーマンスランクは変わらない

この設定をオン / オフしても、アバターのパフォーマンスランクは変わりません。

触覚アプリ向けの Contact Receiver はすべて **Local Only** で作られます。VRChat は Local Only の Receiver をパフォーマンスランクの Contacts 数に数えないため（[VRChat 公式ドキュメント](https://creators.vrchat.com/common-components/contacts/#filtering)）、オンにしてもランクは下がらず、オフにしてもランクは上がりません。触覚アプリ向けのパラメータも Contacts ではないのでランクには関係ありません。

SPS3 で Socket に Depth Animations か Plug Entry Radius Animations を設定している場合、深さを測る Receiver のうちそれらが使うもの（既定では 2 個とも）は共有され、ランクに数えられます。共有された Receiver はこの設定をオフにしても残るので、オン / オフでランクが変わらないことは同じです。

ただし、Local Only の Contacts にも **1アバターあたり 256 個**という上限があります。触覚アプリ向けの Receiver はこの上限には数えられます。

## いつオフにするか

OSC 触覚アプリを使わないなら、オフにしても失うものはありません。Socket / Plug の数が多く、Local Only の Contacts が 256 個の上限に近いアバターでは、オフにすると余裕ができます。

後で触覚アプリを使いたくなったら、設定を戻してビルドし直してください。設定はアバターに残らないため、ビルドした PC の設定がそのまま反映されます。
