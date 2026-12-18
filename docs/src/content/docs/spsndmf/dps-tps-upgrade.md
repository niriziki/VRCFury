---
title: DPS / TPS が残っているアバター
sidebar:
  order: 10
---

SPS for NDMF は、アバターに残っている DPS / TPS を自動では SPS に変換しません。DPS や TPS をそのまま使い続けたい場合も、特別な設定は不要です。

SPS の Plug / Socket が付いていない DPS / TPS に、ビルド時に何をするかは、SPS2 と SPS3 で違います。

| SPS2（1.1442.x まで） | SPS3（1.1551.0 以降） |
|---|---|
| 接触判定用の Contact Sender を追加する | 何もしない |

どちらの世代でも、DPS / TPS のマテリアル・シェーダー・アニメーションは書き換えません。このページで説明するビルド時の動作は、どれもオフにできません。

## Plug / Socket が付いていない DPS / TPS

### SPS3

DPS / TPS のマテリアル・シェーダー・ライト・アニメーションは、そのまま残ります。SPS for NDMF はこれらに何も追加しません。

### SPS2

SPS2 は、アバターに SPS の Plug または Socket が1つでもあるとき、ビルド時のアバターの次の部位に **Contact Sender** を追加していました（VRCFury 由来の機能で、元の名前は "Auto-Upgrade DPS with contacts"）。SPS コンポーネントが1つも無いアバターでは、何もしませんでした。相手の SPS が「ここに Plug / Socket がある」と検出するためのもので、他のアバターの SPS の触覚通知や Depth Animations を反応させられました。

- **DPS / TPS のマテリアルが付いた Renderer** — Plug 相当の Sender
- **DPS のライト（Hole / Ring）を持つオブジェクト** — Socket 相当の Sender

追加されるのは Sender だけで、SPS の変形、SPS メニューの項目、[OGB Haptics](/spsndmf/ogb-haptics/) 用の受信部品は付きませんでした。DPS のライトも、削除も移動もされませんでした。

TPS が自前で持っている Sender（`TPS_Pen_Penetrating` などのタグを持つもの）は削除され、SPS が生成する同等の Sender に置き換わっていました。

### SPS2 から SPS3 に上げると変わること

- **DPS の部位**: Contact Sender が付かなくなります。DPS 自体は Contacts を持たないので、相手の SPS の触覚通知や Depth Animations は、Plug / Socket を付けていない DPS の部位には反応しなくなります。点光源で曲がる動き（DPS 同士、相手の SPS の Plug が自分の DPS の Socket に向かう動きなど）は変わりません。
- **TPS の部位**: TPS が自前で持っている Sender が、削除されずにそのまま残ります。

相手の SPS に反応させたい DPS の部位には、SPS の Plug / Socket を付けてください（次の節）。

## DPS / TPS の上に付けた Plug / Socket

DPS / TPS の部位に SPS の Plug / Socket を付けている場合は、SPS3 はビルド時にその設定を読み取って使います。シーン上のアバターは書き換えません。

- **Plug** — Plug のメッシュに DPS / TPS のマテリアルが使われていると、そのマテリアルとメッシュから位置・向き・長さ・太さ・マスクを読み取り（長さ・太さ・マスクを Plug で指定済みなら、その値を使います）、変形をオンにします。TPS のマテリアルに変形のオン / オフが設定されていれば、それも引き継ぎます。Plug のインスペクターには、マテリアルを通常のシェーダーのものに置き換えるよう警告が出ます。
- **Socket** — **Enable Deformation** がオフの Socket の中に DPS のライト（入口と向きを示す 2 つ一組のもの）があると、その位置・向き・種類（Hole / Ring）を読み取り、変形をオンにします。
- **Socket の中の DPS のライト** — Enable Deformation のオン / オフに関係なく、ビルド後のアバターからは取り除かれます。SPS の Socket が自分で点光源を出すので（[Legacy Compatibility](/spsndmf/socket/#legacy-compatibilityレガシー互換)）、既定の設定なら、相手の DPS / TPS の Plug は引き続きこの Socket に向かって曲がります。

## SPS に置き換える

**Tools → SPSNDMF → SPS → Upgrade DPS to SPS** を使うと、選択中のアバターの DPS / TPS 構成を SPS の Plug / Socket に置き換えられます。古いライト・Contacts と、アニメーターのレイヤー・パラメーター・メニューの項目を削除する、シーン上のアバターとそのアセットを実際に書き換える操作です。実行前に変更内容の一覧が表示され、確認してから適用できます。上で説明したビルド時の動作では、こうした書き換えは行われません。

ほかの人の DPS / TPS とどう反応するかは [以前の方式との互換](/spsndmf/versions/#以前の方式との互換) を参照してください。
