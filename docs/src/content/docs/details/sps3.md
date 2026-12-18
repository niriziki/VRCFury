---
title: SPS3 の詳細
sidebar:
  order: 0
---

これは **SPS3**（1.1551.0 以降の SPS for NDMF が実装している方式）のしくみです。SPS1・SPS2 との違いは [SPS1・SPS2・SPS3](/spsndmf/versions/) を参照してください。実用的な設定項目だけを知りたい場合は、このページを読む必要はありません。

## SPS の変形

[Plug](/spsndmf/plug/) は、近くにある [Socket](/spsndmf/socket/) の方向へ向けて、GPU 上のシェーダー計算によってリアルタイムに曲がります。この処理はビルド時に Plug のシェーダーへ組み込まれます。ここは SPS1・SPS2 と同じです。

どの Socket に向かえるかは、Plug と Socket の **チャンネル**（Channels）で決まります。同じチャンネルを持つ Plug と Socket だけが反応します。どのアバターも既定で共通の公開チャンネルを持つので、ふつうは設定しなくても反応します。SPS2 ではタグで絞り込んでいたものが、SPS3 でチャンネルに置き換わりました。

## 位置を伝えるしくみ（動作原理）

SPS3 は、Socket の位置を **VRChat の Contacts** で Plug へ伝えます。SPS1 は Unity の点光源、SPS2 は共有テクスチャで伝えていました。

1. Socket は、入口に Contact Sender を 1 つ置きます。Sender の大きさに、Socket の種類（Hole / Ring など）や Guided Path の情報を書き込んでおきます。
2. Plug は、自分の長さの 1.6 倍の範囲を見張る Contact Receiver を持ちます。この Receiver は、見つけた Sender の位置などを、Plug のマテリアルへ直接書き込みます（VRChat SDK 3.10.6 で入った、Contact の情報をマテリアルへ渡す機能です）。
3. Plug のシェーダーは、マテリアルに書き込まれた情報を読んで、メッシュを Socket へ向けて曲げます。

Socket が Guided Path（中継地点）を持つ場合は、中継地点ごとにも Sender を置き、Plug は経路用の Receiver でそれを受け取ります。

SPS2 と同じく、SPS 同士の位置の伝達に Unity の点光源を使いません。そのため、[SPS1](/details/sps1/) のような「同時に認識できる Socket 数の実質的な上限」や「VRChat のライト設定への依存」がありません（以前の方式の Plug のために点光源を出している間の制限は、下の「以前の方式とのやり取り」を参照）。

SPS2 のような専用の Mesh Renderer や、シェーダー間で受け渡すテクスチャは使いません。そのため、Socket・Plug ごとに Mesh Renderer やマテリアルスロットが増えることはありません。

:::note
Plug / Socket が組み立てられるのは、PC 向けにビルドするときだけです。Android など PC 以外に向けてビルドすると、Plug は変形せず、Socket はメニューの項目とパラメーターだけが作られます。
:::

## Socket 側の反応（挿入時の変形）

Socket 自体は SPS のシェーダーで変形しません（シェーダーで曲がるのは Plug のメッシュです）。Socket が挿入に応じて見た目を変える（穴が開く等）場合は、Socket の **Depth Animations** や **Plug Entry Radius Animations** を使います。どちらも Contacts で相手の Plug を測り、あらかじめ用意したブレンドシェイプやアニメーションを動かす仕組みです。

- **Depth Animations** は、挿入の深さに応じて動きます。SPS1・SPS2 にもある機能です。
- **Plug Entry Radius Animations** は、入口での Plug の太さに応じて動きます。SPS3 で加わった機能です。

設定方法は [Socket](/spsndmf/socket/) を参照してください。

## 以前の方式とのやり取り

SPS2・SPS1・DPS・TPS とのやり取りには、SPS3 同士とは別の部品を使います。どれを作るかは [SPS Options](/spsndmf/sps-options/) の Legacy Compatibility で決まります。

- **DPS/TPS/SPS1/SPS2 Plugs**（既定でオン）: Socket ごとに点光源を 2 つ置きます（SPS2 と同じ数です）。以前の方式の Plug は、この点光源を目印に曲がります。
  - 点光源は、ゲーム内のメニューで **Legacy Mode**（既定でオン）をオンにしている間だけ点きます。
  - Legacy Mode がオンの間は、Socket を 1 つ ON にすると他の Socket が OFF になります。点光源を目印にする Plug は、点光源を出している Socket が近くに複数あると正しく見分けられないためです（[SPS1 の詳細](/details/sps1/)）。SPS2 のメニューの Legacy Compatibility と同じ役割です。
- **DPS/TPS/SPS1/SPS2 Sockets**（既定でオン）: Plug ごとに、以前の方式の Socket が反応する Contact Sender を 2 つ追加します。また、Plug が以前の方式の Socket の点光源や Contacts も読み取るようになります。Legacy Mode には関係なく働きます。

以前の方式の相手に伝わるのは、Socket の入口の位置・向き・種類（Hole / Ring）までです。Guided Path の中継地点と、自分で追加したチャンネルは伝わりません（[以前の方式との互換](/spsndmf/versions/#以前の方式との互換)）。

## 使用する Contacts

SPS3 の Contacts は次のとおりです（**P** = Plug の数、**S** = Socket の数。Sender は発信、Receiver は受信。「ランク」列は VRChat のパフォーマンスランクの Contacts 数に数えられるかどうか）。

| 用途 | 種別 | Plug 側 | Socket 側 | ランク | 役割 | 有効になる条件 |
|---|---|---|---|---|---|---|
| 位置の発信 | Sender | 1×P | 1×S | 数える | 「ここに Plug／Socket がある」と発信する。大きさに、Plug は長さと太さを、Socket は種類と Guided Path の情報を書き込む | Plug は Plug が有効な間／Socket はメニュー ON の間 |
| Plug の外形の発信 | Sender | 1×P | — | 数える | Plug の外形（長さと太さ）を発信する | Plug が有効な間 |
| Socket の位置の受信 | Receiver | 2×P | — | 数える | 自分の Socket 用と相手の Socket 用。見つけた Socket の位置を Plug のマテリアルへ書き込む。範囲は Plug の長さの 1.6 倍 | Plug が有効な間 |
| Guided Path の受信 | Receiver | 1×P | — | 数える | 中継地点の位置を Plug のマテリアルへ書き込む。受け取るのは中継地点の Sender だけで、範囲は半径 100 m | 上の Receiver が Socket を見つけている間だけ |
| いちばん近い Socket の選択 | Receiver | 2×P | — | 数える | いちばん近い Socket までの距離を測る。その位置での Plug の太さを Socket に伝えるために使う | 近くに Socket がある間、2 つのうち 1 つだけ |
| 大きさの測定 | Receiver | 1×P | — | 数える | アバターの実際の大きさを測る。SPS2 では Depth Animations などを使うときだけ作られたが、SPS3 では Plug ごとに必ず作られる | Plug が有効な間 |
| 大きさの測定 | Sender | 1（アバターで共有） | — | 数える | 上の Receiver が読む | 常時 |
| Guided Path の中継地点 | Sender | — | 中継地点ごとに 1 | 数える | 中継地点の位置を発信する | Socket のメニュー ON の間 |
| 以前の方式の Socket 向け（**DPS/TPS/SPS1/SPS2 Sockets**。既定でオン） | Sender | 2×P | — | 数える | 以前の方式の Socket が、この Plug を見つけるための発信 | Plug が有効な間（Legacy Mode には関係しない） |
| 以前の TPS の Plug のアニメーション向け（**TPS Plug Animations**。既定でオフ） | Sender | — | 1×S | 数える | TPS の Plug に組まれたアニメーションを動かすための発信 | Legacy Mode がオンの間 |
| 触覚通知（OGB）の深さ | Receiver | — | 2×S | 数えない（Local Only） | 相手の Plug との距離を測り、触覚アプリに伝える | Socket のメニュー ON の間 |
| 触覚通知（OGB）の接触 | Receiver | 3×P | 0〜3×S | 数えない（Local Only） | 手や相手の Plug / Socket が触れたことを、触覚アプリに伝える | 自分のクライアントで、かつ OSC 触覚アプリを起動している間だけ |
| Auto 選択 | Receiver | — | 1（アバターで共有） | 数えない（Local Only） | 近くの Plug に応じて Socket を自動で選ぶ。Auto の対象になる Socket が 1 つでもあれば作られる（SPS2 は 2 つ以上のとき） | 自分のクライアントで、メニューの Auto がオンの間 |

- 触覚通知の 2 行は、[Enable SPS Haptics](/spsndmf/ogb-haptics/) をオフにすると生成されません。
- 触覚通知（接触）の Socket 側の数は、Socket の置き場所で変わります。腰にある Hole の Socket では手で触れたとき用の 2 個が、腰の前側にある Socket ではさらに 1 個が作られます。
- Socket に Depth Animations・Plug Entry Radius Animations を設定すると、触覚通知（深さ）の Receiver のうち、アニメーションが反応する相手の分をそれらと共有し、ランクに数えられるようになります。自分と相手の両方に反応させる場合（既定）は、近いほうを選ぶ Receiver も 2 個加わります。
- 腰に付けた Plug（変形あり）があると、足の付け根の間隔を測る Receiver がアバターに 1 個加わります（ランクに数えられます）。
- Plug の対象メッシュ（レンダラー）の数が多いと、「Socket の位置の受信」と「Guided Path の受信」の Receiver が増えます。Receiver 1 つが書き込めるレンダラーの数に、VRChat SDK の上限があるためです。

### パフォーマンスランクに数えられる数

VRChat は **Local Only** の Contact Receiver をパフォーマンスランクの Contacts 数に数えません（[VRChat 公式ドキュメント](https://creators.vrchat.com/common-components/contacts/#filtering)）。SPS3 で Local Only なのは触覚通知（OGB）と Auto 選択の Receiver で、それ以外は数えられます。

Depth Animations・Guided Path を使わず、SPS Options が既定のとき、数は次のとおりです。

| | 数 | Plug 1・Socket 1 のとき |
|---|---|---|
| 生成される総数 | 13 ×（Plug 数）＋ 3〜6 ×（Socket 数）＋ 2〜3 | 18〜22 個 |
| うちランクに数えられる数 | 10 ×（Plug 数）＋ 1 ×（Socket 数）＋ 1〜2 | 12〜13 個 |

- 総数の「＋ 2〜3」は、アバターで共有の 2 個（大きさの測定の Sender と Auto 選択の Receiver）と、腰に付けた Plug があるときの Receiver 1 個です。ランクに数えられないのは、Auto 選択の Receiver だけです。
- SPS Options で **DPS/TPS/SPS1/SPS2 Sockets** をオフにすると、Plug 1 つにつき 2 個減ります。**DPS/TPS/SPS1/SPS2 Plugs** をオフにしても、Contacts の数は変わりません（減るのは点光源です）。
- Socket がメニューで OFF でも、ランクは生成された数で計算されるので Socket 分は減りません。

### 実際に有効な Contacts の数

干渉のしやすさは、生成された総数よりも**同時に有効な数**で決まります。通常のプレイ（OSC 触覚アプリなし、Auto はオフ）で実際に有効な Contacts の数は、**Plug の数**と、**メニューで ON にしている Socket の数**で決まります（OFF の Socket は 0）。

| 世代 | 実際に有効な数（おおよそ） | Plug 1・ON の Socket 1 のとき |
|---|---|---|
| SPS1 | 18 ×（Plug 数）＋ 6〜13 ×（ON の Socket 数） | 約 24〜31 個 |
| SPS2 | 4 ×（Plug 数）＋ 2 ×（ON の Socket 数）＋ 0〜1 | 約 6 個 |
| SPS3 | 7〜9 ×（Plug 数）＋ 3 ×（ON の Socket 数）＋ 1〜2 | 約 11〜14 個 |

SPS2 の「＋ 0〜1」は Auto 選択用の Receiver で、Auto の対象になる Socket が 2 個以上あると作られ、Auto がオフでも有効です（Local Only）。

SPS3 の内訳は次のとおりです。

- **Plug 1 つにつき 7 個**: 発信 4（位置・外形・以前の方式向け 2）と、受信 3（Socket の位置 2・大きさの測定 1）。近くに Socket があると、Guided Path の受信と、いちばん近い Socket の選択が加わって 9 個になります。
- **ON の Socket 1 つにつき 3 個**: 位置の発信 1 と、触覚通知（深さ）の Receiver 2。
- **＋ 1〜2**: アバターで共有の、大きさの測定の Sender。腰に付けた Plug があると、足の付け根の間隔を測る Receiver が加わります。

SPS2 より多いのは、SPS3 が位置の伝達そのものに Contacts を使うためです。SPS1 より少ないのは、触覚通知（接触）の Receiver が触覚アプリを起動している間しか有効にならないためと、SPS1 にあった半径 3 m の「SPS Plus」Receiver が無いためです。

## NDMF ビルドでの処理の流れ

SPS for NDMF は、NDMF の非破壊ビルドの中で、Modular Avatar より前にアバター上の Plug / Socket を処理します。この処理は、アバター上に Plug または Socket が1つも無い場合は実行されません。また、SPS for NDMF は Plug / Socket 以外の VRCFury コンポーネント（[Global Collider](/migrator/global-collider/) や [Haptic Touch](/migrator/haptic-touch/) など）には影響を与えません。

アバターに DPS / TPS の設定が残っている場合の扱いは [DPS / TPS が残っているアバター](/spsndmf/dps-tps-upgrade/) を参照してください。
