---
title: SPS3 の詳細
sidebar:
  order: 0
---

これは **SPS3**（1.1551.0 以降の SPS for NDMF が実装している方式）のしくみです。SPS1・SPS2 との違いは [SPS1・SPS2・SPS3](/spsndmf/versions/) を参照してください。実用的な設定項目だけを知りたい場合は、このページを読む必要はありません。

## SPS の変形

[Plug](/spsndmf/plug/) は、近くにある [Socket](/spsndmf/socket/) の方向へ向けて、GPU 上のシェーダー計算によってリアルタイムに曲がります。この処理はビルド時に Plug のシェーダーへ組み込まれます。

どの Socket に向かえるかは、Plug と Socket の **チャンネル**（Channels）で決まります。同じチャンネルを持つ Plug と Socket だけが反応します。どのアバターも既定で共通の公開チャンネルを持つので、ふつうは設定しなくても反応します。

## 位置を伝えるしくみ（動作原理）

SPS3 は、Socket の位置を **VRChat の Contacts** で Plug へ伝えます。

1. Socket は、入口に Contact Sender を 1 つ置きます。Sender の大きさに、Socket の種類（Hole / Ring など）や Guided Path の情報を書き込んでおきます。
2. Plug は、自分の長さの 1.6 倍の範囲を見張る Contact Receiver を持ちます。この Receiver は、見つけた Sender の位置などを、Plug のマテリアルへ直接書き込みます（VRChat SDK 3.10.6 で入った、Contact の情報をマテリアルへ渡す機能です）。
3. Plug のシェーダーは、マテリアルに書き込まれた情報を読んで、メッシュを Socket へ向けて曲げます。

Socket が Guided Path（中継地点）を持つ場合は、中継地点ごとにも Sender を置き、Plug は経路用の Receiver でそれを受け取ります。

SPS2 のような専用の Mesh Renderer や、シェーダー間で受け渡すテクスチャは使いません。そのため、Socket・Plug ごとに Mesh Renderer やマテリアルスロットが増えることはありません。

:::note
Plug / Socket が組み立てられるのは、PC 向けにビルドするときだけです。Android など PC 以外に向けてビルドすると、Plug は変形せず、Socket はメニューの項目とパラメーターだけが作られます。
:::

## Socket 側の反応（挿入時の変形）

Socket 自体は SPS のシェーダーで変形しません。Socket が挿入に応じて見た目を変える（穴が開く等）場合は、Socket の **Depth Animations** や **Plug Entry Radius Animations** を使います。どちらも Contacts で相手の Plug を測り、あらかじめ用意したブレンドシェイプやアニメーションを動かす仕組みです。Depth Animations は挿入の深さに、Plug Entry Radius Animations は入口での Plug の太さに応じて動きます。設定方法は [Socket](/spsndmf/socket/) を参照してください。

## 以前の方式とのやり取り

SPS1・SPS2・DPS・TPS とのやり取りには、SPS3 同士とは別の部品を使います。どれを作るかは [SPS Options](/spsndmf/sps-options/) の Legacy Compatibility で決まります。

- **DPS/TPS/SPS1/SPS2 Plugs**（既定でオン）: Socket ごとに点光源を 2 つ置きます。以前の方式の Plug は、この点光源を目印に曲がります。点光源は、ゲーム内のメニューで **Legacy Mode** をオンにしている間だけ点きます。
- **DPS/TPS/SPS1/SPS2 Sockets**（既定でオン）: Plug ごとに、以前の方式の Socket が反応する Contact Sender を 2 つ追加します。また、Plug が以前の方式の Socket の点光源や Contacts も読み取るようになります。

## 使用する Contacts

SPS3 の Contacts は次のとおりです（**P** = Plug の数、**S** = Socket の数。Sender は発信、Receiver は受信。「ランク」列は VRChat のパフォーマンスランクの Contacts 数に数えられるかどうか）。

| 用途 | 種別 | Plug 側 | Socket 側 | ランク | 有効になる条件 |
|---|---|---|---|---|---|
| 位置の発信 | Sender | 1×P | 1×S | 数える | Plug は Plug が有効な間／Socket はメニュー ON の間 |
| Plug の外形の発信 | Sender | 1×P | — | 数える | Plug が有効な間 |
| Socket の位置の受信（マテリアルへ書き込む） | Receiver | 3×P | — | 数える | Plug が有効な間 |
| Plug の太さの測定（自分用・相手用の組） | Receiver | 2×P | — | 数える | 同時に有効になるのは、2 つのうち多くても 1 つ |
| 大きさの測定 | Receiver | 1×P | — | 数える | Plug が有効な間 |
| 大きさの測定 | Sender | 1（アバターで共有） | — | 数える | 常時 |
| Guided Path の中継地点 | Sender | — | 中継地点ごとに 1 | 数える | Socket のメニュー ON の間 |
| 以前の方式の Socket 向け（**DPS/TPS/SPS1/SPS2 Sockets**） | Sender | 2×P | — | 数える | Plug が有効な間 |
| 以前の TPS の Plug のアニメーション向け（**TPS Plug Animations**） | Sender | — | 1×S | 数える | Legacy Mode がオンの間 |
| 触覚通知（OGB） | Receiver | 3×P | 2〜5×S | 数えない（Local Only） | [Enable SPS Haptics](/spsndmf/ogb-haptics/) をオフにすると生成されない |
| Auto 選択 | Receiver | — | 1（アバターで共有） | 数えない（Local Only） | Auto の対象になる Socket があり、メニューで Auto をオンにしている間 |

- 「Socket の位置の受信」は、自分の Socket 用、相手の Socket 用、Guided Path 用の 3 つです。Plug のメッシュ（レンダラー）の数が多いと、この 3 つが組で増えます。
- 触覚通知の Socket 側の数は、Socket の置き場所によって変わります（腰まわりの Socket で増えます）。
- Depth Animations・Plug Entry Radius Animations を設定すると、そのための Receiver が増えます。

### パフォーマンスランクに数えられる数

VRChat は **Local Only** の Contact Receiver をパフォーマンスランクの Contacts 数に数えません（[VRChat 公式ドキュメント](https://creators.vrchat.com/common-components/contacts/#filtering)）。SPS3 で Local Only なのは触覚通知（OGB）と Auto 選択の Receiver で、それ以外は数えられます。

Depth Animations・Guided Path を使わず、SPS Options が既定のとき、ランクに数えられるのは **10 ×（Plug 数）＋ 1 ×（Socket 数）＋ 1** です。Plug 1・Socket 1 なら 12 個です。SPS Options で **DPS/TPS/SPS1/SPS2 Sockets** をオフにすると、Plug 1 つにつき 2 個減ります。Socket がメニューで OFF でも、ランクは生成された数で計算されるので Socket 分は減りません。

## NDMF ビルドでの処理の流れ

SPS for NDMF は、NDMF の非破壊ビルドの中で、Modular Avatar より前にアバター上の Plug / Socket を処理します。この処理は、アバター上に Plug または Socket が1つも無い場合は実行されません。また、SPS for NDMF は Plug / Socket 以外の VRCFury コンポーネント（[Global Collider](/migrator/global-collider/) や [Haptic Touch](/migrator/haptic-touch/) など）には影響を与えません。

アバターに DPS / TPS の設定が残っている場合の扱いは [DPS / TPS が残っているアバター](/spsndmf/dps-tps-upgrade/) を参照してください。
