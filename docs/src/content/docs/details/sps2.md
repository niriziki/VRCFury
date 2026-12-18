---
title: SPS2 の詳細
sidebar:
  order: 1
---

これは **SPS2**（1.x 系のうち 1.1442.x までの SPS for NDMF が実装している方式）のしくみです。1.1551.0 以降は SPS3 です（[SPS3 の詳細](/details/sps3/)）。世代ごとの違いは [SPS1・SPS2・SPS3](/spsndmf/versions/) を参照してください。実用的な設定項目だけを知りたい場合は、このページを読む必要はありません。

## SPS の変形

[Plug](/spsndmf/plug/) は、近くにある [Socket](/spsndmf/socket/) の方向へ向けて、GPU 上のシェーダー計算によってリアルタイムに曲がります。この処理はビルド時に Plug のシェーダーへ組み込まれます。

近くに複数の Socket がある場合は、タグ設定などをもとに対象が自動的に選ばれます。

## 位置を伝えるしくみ（動作原理）

SPS2 は、Socket の位置や種類を **共有テクスチャ**を介して Plug へ伝えます。Socket 側のシェーダーが「どこに、どの種類の Socket があるか」を1枚のテクスチャに書き込み、Plug 側のシェーダーがそのテクスチャを読み取って、メッシュを対象の Socket へ向けて曲げます。GPU 上のシェーダー同士が共有のテクスチャをやり取りの場として使うイメージです。

Unity の点光源を使わないため、[SPS1](/details/sps1/) のような「同時に認識できる Socket 数の実質的な上限」や「VRChat のライト設定への依存」がありません。多数の Plug / Socket を同時に扱えるほか、この方式によってタグでの絞り込みや複数段の経路（Guided Path）といった高度な指定も可能になっています。

ただし、SPS1・DPS・TPS の Plug に見つけてもらうための点光源を出す Socket（**Enable Legacy Compatibility** がオン。既定でオン）どうしは、ゲーム内のメニューの **Legacy Compatibility**（既定でオン）がオンの間、1 つずつしか ON にできません。点光源を目印にする Plug は、SPS1 と同じ制約を受けるためです。

この共有テクスチャは、実行時にシェーダー間でデータを受け渡すための一時的なもので、アバターに保存されるテクスチャ（画像アセット）ではありません。そのため、パフォーマンスランクの Texture VRAM には計上されません。

## Socket 側の反応（挿入時の変形）

Socket 自体は SPS のシェーダーで変形するわけではありません（シェーダーで曲がるのは Plug のメッシュです）。Socket が挿入に応じて見た目を変える（穴が開く等）場合は、Socket の **Depth Animations** を使います。これは VRChat の Contacts で挿入の深さを測り、あらかじめ用意したブレンドシェイプやアニメーションを駆動する仕組みです。

この Depth Animations の仕組みは **SPS1 でも SPS2 でも同じ**です。SPS1 から SPS2 で変わったのは Plug が Socket へ向かうときの「位置の伝え方」（点光源 → 共有テクスチャ）だけで、Socket 側の反応のしくみは変わっていません。設定方法は [Socket](/spsndmf/socket/) の Depth Animations を参照してください。

## 使用する Contacts

SPS2 の「Plug が Socket へ曲がる」というコアな動きは[共有テクスチャ](#位置を伝えるしくみ動作原理)で行うため、**Contacts を必要としません**。Contacts は、次の付加機能のためだけに使われます（**P** = Plug の数、**S** = Socket の数。Sender は発信、Receiver は受信。「ランク」列は VRChat のパフォーマンスランクの Contacts 数に数えられるかどうか）。

| 用途 | 種別 | Plug 側 | Socket 側 | ランク | 役割 | 有効になる条件 |
|---|---|---|---|---|---|---|
| 位置ビーコン | Sender | 4×P | 2×S | 数える | 「ここに Plug／Socket がある」と発信する。下の Receiver が読む | Plug は常時／Socket はメニュー ON 時 |
| 触覚通知（OGB） | Receiver | 8×P | (4〜11)×S | 数えない（Local Only） | 位置ビーコンを検知し、触覚アプリに接触・挿入を伝える | OSC 触覚アプリを起動している間だけ（[Enable SPS Haptics](/spsndmf/ogb-haptics/) をオフにすると生成されない） |
| Depth Animations | Receiver | (1〜2)×P | (2〜4)×S | 数える | 挿入の深さを測り、ブレンドシェイプ等を動かす | [Depth Animations](/spsndmf/socket/) を設定したときだけ |
| スケール検出 | Sender / Receiver | 1×P ＋ 1（アバターで共有） | 1×S | 数える | アバターの実際の大きさを測り、Depth Animations や DPS Tip Light の計算を補正する | Depth Animations・SPS パラメータ注入・DPS Tip Light のいずれかを使う Plug / Socket があるときだけ |
| Auto 選択 | Receiver | — | 1（アバターで共有） | 数えない（Local Only） | 複数の Socket から最寄りを自動で選ぶ | Auto 対象の Socket が2個以上のとき（Auto がオフでも有効） |

### パフォーマンスランクに数えられる数

VRChat は **Local Only** の Contact Receiver をパフォーマンスランクの Contacts 数に数えません（[VRChat 公式ドキュメント](https://creators.vrchat.com/common-components/contacts/#filtering)）。SPS2 で Local Only なのは触覚通知（OGB）と Auto 選択の Receiver で、それ以外は数えられます。

基本的な使い方（Depth Animations 未設定・DPS Tip Light 未使用）でランクに数えられるのは **位置ビーコンだけ**で、**4 ×（Plug 数）＋ 2 ×（Socket 数）** です。Plug 1・Socket 1 なら 6 個です。Socket がメニューで OFF でも、ランクは生成された数で計算されるので Socket 分は減りません。Depth Animations やスケール検出を使うと、その分が加算されます。

**位置ビーコン（Sender）を読むのは、上表の「触覚通知」と「Depth Animations」の Receiver です。** Plug のビーコンは Socket 側のこれらの Receiver が、Socket のビーコンは Plug 側のこれらの Receiver が読みます（読み手は自分・相手どちらのアバターにもあります）。

ただし、**基本的な使い方（触覚アプリなし・Depth Animations 未設定）では、これらの Receiver は動きません**（OGB はゲートで無効、Depth は未設定なら存在しない）。そのため位置ビーコンは、Contacts を使う旧方式（TPS など）との相互検出に残るくらいで、SPS2 のコアな動きは Contacts 抜きで完結します。これが SPS2 で実際に効く Contacts が少ない理由です。位置ビーコンは Socket の「Legacy Compatibility」設定では消えません（この設定は点光源だけを切り替えます）。

### 実際に有効な Contacts の数

干渉のしやすさは、生成された総数よりも**同時に有効な数**で決まります。通常のプレイ（OSC アプリなし、Auto はオフ）で実際に有効な Contacts の数は、**Plug の数**と、**メニューで ON にしている Socket の数**で決まります（OFF の Socket は 0）。

| 世代 | 実際に有効な数（おおよそ） |
|---|---|
| SPS1 | 18 ×（Plug 数）＋ 6〜13 ×（ON の Socket 数） |
| SPS2 | 4 ×（Plug 数）＋ 2 ×（ON の Socket 数）＋ 0〜1 |
| SPS3 | 7〜9 ×（Plug 数）＋ 3 ×（ON の Socket 数）＋ 1〜2 |

SPS2 の「＋ 0〜1」は Auto 選択用の Receiver で、Auto の対象になる Socket が 2 個以上あると作られ、Auto がオフでも有効です（Local Only）。

たとえば Plug 1・ON の Socket 1 なら、SPS1 は約 24〜31 個、SPS2 は約 6 個、SPS3 は約 11〜14 個です（SPS3 の内訳は [SPS3 の詳細](/details/sps3/#実際に有効な-contacts-の数)）。

SPS2 で少ないのは、触覚通知（OGB）の Receiver がゲートで無効だからです（アプリを起動すれば有効になります）。SPS1 はこのゲートが無く、さらに半径3mと大きい「SPS Plus」Receiver も常時有効なため、同時に有効な Contacts がずっと多くなります。

## NDMF ビルドでの処理の流れ

SPS for NDMF は、NDMF の非破壊ビルドの中で、Modular Avatar より前にアバター上の Plug / Socket を処理します。この処理は、アバター上に Plug または Socket が1つも無い場合は実行されません。また、SPS for NDMF は Plug / Socket 以外の VRCFury コンポーネント（[Global Collider](/migrator/global-collider/) や [Haptic Touch](/migrator/haptic-touch/) など）には影響を与えません。
