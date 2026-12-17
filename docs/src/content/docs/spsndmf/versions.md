---
title: SPS1・SPS2・SPS3
sidebar:
  order: 3
---

SPS には **SPS1**・**SPS2**・**SPS3** の 3 つの世代があります。どれが動くかは、インストールした SPS for NDMF のバージョンで決まります。

| 世代 | SPS for NDMF のバージョン | 相当する VRCFury のバージョン | 位置の伝え方 |
|---|---|---|---|
| SPS1 | 0.1.x | 〜 1.1348.0 | Unity の点光源 |
| SPS2 | 1.x のうち 1.1442.x まで | 1.1349.0 〜 1.1442.x | 共有テクスチャを介したシェーダー間の受け渡し |
| SPS3 | 1.1551.0 以降 | 1.1551.0 以降 | VRChat の Contacts（Plug 側の Receiver が、Socket の位置を Plug のマテリアルへ直接書き込む） |

1.x のバージョン番号は、同梱している VRCFury のバージョンと同じ番号です（例：1.1551.0）。SPS for NDMF 独自の修正では、パッチ番号だけが上がります（1.1551.1、1.1551.2 …）。

既存の VRCFury アバターを移行する場合は、そのアバターが使っていた VRCFury のバージョンが、どの世代に合わせればよいかの目安になります。

## どれを使うか

新しく導入するなら **SPS3（1.1551.0 以降）** を選んでください。SPS3 には VRChat SDK 3.10.6 以降が必要です（[インストール](/guides/install/)）。

SPS2 から上げるときに変わる点は [SPS2 から SPS3 へ上げるとき](/spsndmf/upgrade-sps3/) にまとめています。SPS1（0.1.x）と SPS2（1.1442.x まで）も引き続き公開しています。

## 違い

SPS より前から使われている **DPS**・**TPS** も含めて比べると、次のようになります。

| 観点 | DPS | SPS1（0.1.x） | SPS2（〜1.1442.x） | SPS3（1.1551.0〜） |
|---|---|---|---|---|
| Socket 位置の伝え方 | Unity の Point Light | Unity の Point Light | 共有テクスチャ | VRChat の Contacts |
| 同時に有効化できる Socket の数 | 実質1個（既定で自動排他。Dual Mode で2個まで、強い警告付き） | 実質1個（既定で自動排他。Dual Mode で2個まで、強い警告付き） | レガシー互換（Legacy Compatibility）がオンの間は、点光源を出す Socket は1個。オフなら実質無制限 | Legacy Mode がオンの間は1個。オフなら実質無制限 |
| 対象の絞り込み | 無し | 無し | タグ（Include / Exclude Tags） | チャンネル（Channels） |
| 挿入経路 | 単純な変形 | Socket 1つへの直線的な変形のみ | Guided Path（中継地点）に対応 | Guided Path（中継地点 4 つまで）に対応 |
| 挿入時の Socket 側の変形 | あるが設定が複雑（Point Light 式） | ある（Contact 式・Depth Animations） | ある（Contact 式・Depth Animations） | ある（Depth Animations に加え、Plug の太さに応じた Plug Entry Radius Animations） |
| Radius Offset | 無し | 無し | あり | あり（中継地点ごとに設定でき、ずらす量に上限も付けられる） |
| 提供元 | Raliv | VRCFury（SPS） | VRCFury（SPS） | VRCFury（SPS） |

SPS3 の「Legacy Mode」は、以前の方式の Plug に自分の Socket を見つけさせるための、ゲーム内メニューの項目です。既定ではオンで、オンの間は Socket を 1 つ ON にすると他の Socket が OFF になります（次の「以前の方式との互換」を参照）。

それぞれの仕組みは [SPS1 の詳細](/details/sps1/)・[SPS2 の詳細](/details/sps2/)・[SPS3 の詳細](/details/sps3/) を参照してください。設定項目は [Plug](/spsndmf/plug/)・[Socket](/spsndmf/socket/) の各ページにあります。

## SPS1 / DPS 特有の制限: 同時に扱える Socket は実質1個まで

DPS と SPS1 は Unity の点光源で位置を伝えます。**1つのメッシュが同時に認識できる光源は最大4つまで**で、Socket 1つがこのうち複数を使うため、近くに Socket が複数あったり現実の照明などの光源が多いと、Plug 側から認識できない Socket が出てきます。正しく動作させるには、VRChat 側のライト設定（**Pixel Light Count** を High にする等）も必要です。

SPS2 と SPS3 は、SPS 同士のやり取りに点光源を使わないため、この制限を受けません。ただし以前の方式の Plug を自分の Socket に向かわせるための点光源を出している間（SPS2 のレガシー互換、SPS3 の Legacy Mode がオンの間）は、Socket を 1 つずつしか ON にできません。

## SPS1 特有の制限: Contacts の多さによる不具合

SPS1 は、**近くの Socket を探す検出処理**などに **VRChat の Contacts** を多く使います。アバター上の Contacts が多くなると、VRChat 側の不具合により Contacts が正しく機能せず、近くに Socket があっても検出できず変形が発生しないなど、SPS がしばしば動作しないことがあります。

SPS2 では、Socket の検出を[共有テクスチャを介したシェーダー間のやり取り](/details/sps2/)で行うようになり、Contacts の使用数が大幅に減りました。SPS3 は、位置の伝達そのものに Contacts を使います。

## 以前の方式との互換

SPS3 のアバターが、SPS1・SPS2・DPS・TPS のアバターとどう反応するかは、[SPS Options](/spsndmf/sps-options/) の **Legacy Compatibility** で決まります。SPS Options を付けていないときは、既定の設定（下表の「既定」）で動きます。

| 組み合わせ | 必要な設定 | 既定 |
|---|---|---|
| 相手の以前の方式の Plug が、自分の Socket に向かって曲がる | **DPS/TPS/SPS1/SPS2 Plugs** をオンにし、ゲーム内で **Legacy Mode** をオンにする | どちらもオン |
| 自分の Plug が、相手の以前の方式の Socket に向かって曲がる | **DPS/TPS/SPS1/SPS2 Sockets** をオンにする（メニューの操作は不要） | オン |
| 相手の TPS の Plug のアニメーションを、自分の Socket で動かす | **TPS Plug Animations** と **DPS/TPS/SPS1/SPS2 Plugs** をオンにし、Legacy Mode をオンにする | オフ |
| 相手の DPS の Socket のアニメーションを、自分の Plug で動かす | **DPS Socket Animations** と **DPS/TPS/SPS1/SPS2 Sockets** をオンにし、Legacy Mode をオンにする | オフ |

SPS3 同士は、これらの設定に関係なく反応します。

:::note
以前の方式とやり取りできるのは、どのアバターも共通で持つ公開チャンネル（**Include Public SPS Channel**）だけです。自分で追加したチャンネルや Guided Path（中継地点）は、以前の方式の相手には伝わりません。
:::

## リソース消費とパフォーマンスランク

Plug / Socket の数に応じて、次のようなリソースが生成されます（**S** = Socket の数、**P** = Plug の数）。DPS・SPS1・SPS2 の列は一般的な既定設定でのおおよその目安です。SPS3 の列は、Depth Animations と Guided Path を使わず、SPS Options が既定のときの数です。

| リソース | DPS | SPS1 | SPS2 | SPS3 |
|---|---|---|---|---|
| Unity のライト（Point Light） | 2S ＋ P | 2S | 2S（レガシー互換を OFF にすると 0） | 2S（**DPS/TPS/SPS1/SPS2 Plugs** をオフにすると 0。**DPS Socket Animations** をオンにすると ＋P） |
| VRChat Contacts の生成総数 | 0（使わない） | 約 6〜13S ＋ 18P | 約 6〜13S ＋ 12P | S ＋ 10P ＋ 1（触覚アプリ連携をオンにすると、ランクに数えられない Receiver が増える） |
| うちパフォーマンスランクに数えられる数 | 0 | 2S ＋ 10P | 2S ＋ 4P | S ＋ 10P ＋ 1 |
| Mesh Renderer | 0 | 0 | S ＋ P | 0 |
| マテリアルスロット | 0 | 0 | 2S ＋ 2P | 0 |

- **ライト**: SPS3 のライトは、以前の方式の Plug に自分の Socket を見つけさせるためだけのものです。ゲーム内で Legacy Mode をオフにするとライトは消えますが、パフォーマンスランクはアバターに含まれている数で計算されます。ライトをなくしたいときは、SPS Options で **DPS/TPS/SPS1/SPS2 Plugs** をオフにしてビルドしてください。
- **Contacts**: SPS3 は Plug 1 つにつき 8 個の Contacts を使います。**DPS/TPS/SPS1/SPS2 Sockets**（既定でオン）がオンだと、さらに 2 個増えます。Socket は 1 つにつき 1 個で、Guided Path の中継地点 1 つごとに 1 個増えます。「＋ 1」は、Plug があるときにアバターに 1 つだけ作られる、大きさを測るための Contact です。Plug のメッシュ（レンダラー）の数が多い場合や、Depth Animations・Plug Entry Radius Animations・**TPS Plug Animations** を使う場合は、さらに増えます。内訳は [SPS3 の詳細](/details/sps3/#使用する-contacts) を参照してください。
- **Mesh Renderer / マテリアルスロット**: SPS2 は Socket・Plug ごとに専用の Mesh Renderer（マテリアル 2 スロット）を追加していました。SPS3 は追加しません。
- **VRAM**: SPS2 が使う共有テクスチャは、実行時にシェーダー間でデータを受け渡すための一時的なもので、Texture VRAM には計上されません。SPS3 は位置の受け渡しにテクスチャを使いません。

### パフォーマンスランクへの影響

VRChat のアバターパフォーマンスランクは、これらのリソースの量で決まります（具体的な閾値は VRChat 側の仕様によります）。

- **Contacts** は Avatar Dynamics（コンタクト数）に数えられます。Local Only の Receiver（触覚アプリ連携用など）は数えられません（[VRChat 公式ドキュメント](https://creators.vrchat.com/common-components/contacts/#filtering)）。SPS3 では、Plug と Socket の基本の Contacts はどれも数えられます。
- **ライト** は描画（Lights）の統計に数えられます。
- **マテリアルスロット・Mesh Renderer** はそれぞれの統計に数えられます。SPS2 はこれらが Socket・Plug ごとに増え、SPS3 は増えません。

SPS2 から SPS3 に上げると、Mesh Renderer とマテリアルスロットが減る代わりに、ランクに数えられる Contacts が増えます。SPS3 は Constraint も使うので、その数もランクに数えられます。どのリソースがランクに効くかは、アバターの他の要素とあわせて決まります。

### 実際の干渉は「同時に有効な Contacts の数」で決まる

他のアバターとの干渉のしやすさは、生成された Contacts の総数よりも、**実行時に同時に有効になっている Contacts の数**とその**大きさ（半径）**で決まります。

- **Socket の Contacts は、メニューでその Socket を ON にしている間だけ有効**になります（SPS1・SPS2・SPS3 共通）。使っていない Socket の Contacts は干渉しません。
- **SPS2 は、触覚通知（OGB）の Receiver を「自分のクライアントで、かつ OSC 触覚アプリを起動している間」だけ有効にするゲートを持ちます**（SPS1 には無い仕組み）。**Socket を1つ ON にした典型ケースでは、実際に同時有効な Contacts は SPS1 が約24〜31個、SPS2 が約6個**です（内訳は各詳細ページ参照）。
- SPS2 で削除された「SPS Plus」の Receiver は**半径3m**と大きく、干渉しやすいものでした。その削除も干渉低減に効いています。

具体的な内訳は [SPS1 の詳細](/details/sps1/)・[SPS2 の詳細](/details/sps2/)・[SPS3 の詳細](/details/sps3/) を参照してください。
