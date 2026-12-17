---
title: Socket
sidebar:
  order: 5
---

Socket は、SPS の中で Plug を受け入れる側のコンポーネントです。[SPS for NDMF が実際にビルド処理の対象とする](/spsndmf/overview/)2つのコンポーネントのうちの1つです。

:::note
アバターや衣装のプレハブに付いている Socket は、既定ではシーン上で編集できません。編集できるようにする方法は [プレハブの中の Socket / Plug を編集する](/spsndmf/prefab-instances/) を参照してください。
:::

## これは何か

Socket（旧称 Orifice）は、挿入される側の部位に取り付けて使うコンポーネントです。Socket 自身が Plug のように変形するわけではなく、Plug が向かって曲がってくるための「受け入れ側の目印」として機能します。

:::note
SPS1（0.1.x）系を使う場合は、正しく動作させるために VRChat 側の追加設定が必要です。詳しくは [SPS1 の詳細](/details/sps1/#動作に必要な-vrchat-側の設定) を参照してください。
:::

## モードと形状

**Enable Deformation** は、この Socket を SPS の対象にするかどうかのメインスイッチです。オンにすると以下の設定が表示されます。

| 設定 | 内容 |
|---|---|
| Mode | Socket の種類です（選択肢は下表を参照）。Guided Path を追加すると、代わりに中継地点ごとの設定が表示されます。 |
| Radius Offset | Plug の向かう先を、Plug の太さの分だけ Socket の上方向にずらす設定です。手のひらのような「表面に沿わせる」用途向けです。 |
| Limit Radius Offset / Maximum (Local) | Radius Offset でずらす量に上限を付けます。上限は Socket のローカル単位で指定し、アバターの大きさに合わせて変わります。SPS3 の Plug にだけ効きます。 |
| Guided Path | **Add Guided Path Node** で中継地点（Transform）を最大4つまで追加できます。追加すると、Plug は Socket の入口から、その地点を順にたどるように曲がります。 |

Mode の選択肢：

| Mode | 内容 |
|---|---|
| Auto | 取り付けた場所から自動的に判定します。Hips（腰）・Head（頭）・Jaw（あご）では Hole、それ以外では Ring になります。腰の Socket でも、名前に「Rubbing」または「Job」を含むものは Ring になります。 |
| Hole | 穴のように奥で収束するタイプです。 |
| Ring | 輪のような形状で、両側から挿入できます。 |
| One-Way Ring (Uncommon) | Ring と似た形状ですが、片側からのみ挿入できます（通常はほとんど使いません）。 |

### Guided Path の中継地点

Guided Path を追加すると、入口（Entrance）と各中継地点（Node）が並びます。それぞれに次の設定があります。

| 設定 | 内容 |
|---|---|
| Radius Offset / Limit Radius Offset | 上と同じです。地点ごとに設定できます。 |
| Collapse until next node | 次の地点までの区間で、Plug を Hole のように奥へ収束させます。 |
| Collapse plug at exit | 最後の地点で、Plug を Hole のように収束させます。オフにすると Ring のように抜けます。 |

Guided Path は SPS3 の Plug にだけ効きます。以前の方式の Plug は、入口に置かれる点光源に向かって曲がります（[以前の方式との互換](/spsndmf/versions/#以前の方式との互換)）。

## Legacy Compatibility（レガシー互換）

以前の方式（SPS1・SPS2・DPS・TPS）の Plug がこの Socket に向かって曲がれるようにする設定です。Socket から点光源を出し、以前の方式の Plug はそれを目印にします。

点光源を出すかどうかは、Socket ごとではなく、アバター全体の [SPS Options](/spsndmf/sps-options/) の **DPS/TPS/SPS1/SPS2 Plugs** で決まります（既定でオン）。点光源は、ゲーム内のメニューで **Legacy Mode** をオンにしている間だけ点きます。SPS Options でオフにしていると、このセクションにその旨の警告が出て、以下の設定は効きません。

| 設定 | 内容 |
|---|---|
| Override Legacy Type / Legacy Type | 以前の方式の Plug に伝える Socket の種類（Hole / Ring）を、上の Mode とは別に指定します。オフの場合は Mode の判定結果がそのまま使われます。 |
| Override Legacy Offset / Legacy Entry Offset | 点光源を置く位置を、Socket からの相対位置で手動指定します。オフの場合は下記の自動配置になります。 |

### Radius Offset が以前の方式の Plug に与える影響

入口の Radius Offset は、SPS3 の Plug と以前の方式の Plug で効き方が異なります。

| Plug の方式 | Radius Offset ON のときの動き |
|---|---|
| SPS3 | Plug 自身の太さ（半径）の分だけ、向かう先を Socket の上方向にずらします。太さは Plug ごとに違うため、ずれ幅も Plug ごとに変わります。 |
| SPS1 / SPS2 / DPS / TPS | 点光源の位置を Socket の上方向に **0.03（Socket のローカル単位）** だけずらします。点光源では Socket 側が Plug の太さを知る手段がないため、固定値で近似しています。 |

Override Legacy Offset をオンにすると、以前の方式向けのこの自動オフセットは使われず、Legacy Entry Offset の値がそのまま点光源の位置になります（SPS3 の Plug への効き方は変わりません）。たとえば Legacy Entry Offset を `(0, 0.03, 0)` にすると Radius Offset ON の自動配置と同じになり、`(0, 0, 0)` にすると Radius Offset を SPS3 の Plug にだけ効かせて以前の方式の Plug には効かせない、という使い方ができます。

## メニュートグル

**Enable Menu Toggle** をオンにすると、この Socket をアバターのメニューから ON / OFF できるようになります。

| 設定 | 内容 |
|---|---|
| Name in menu | メニュー上に表示する名前です。 |
| Menu Icon | メニューに表示するアイコンです。 |
| Include in Auto selection? | 近くの Plug に応じて自動的に選ばれる「Auto」の対象に含めるかどうかです。検出用の Contacts は、SPS2・SPS3 ではアバター全体で共有の1個ですが、SPS1（0.1.x）では Auto 対象の Socket ごとに1個使います。 |
| Use a global parameter / Parameter Name | オンにすると、ON / OFF を保持するパラメーターの名前を自分で決められます。オフのときは自動で名前が付きます。同じ名前を複数の Socket に使うと、ビルドがエラーになります。 |
| Additional Actions While Menu Item is Active | この Socket がメニューで ON になっている間だけ実行するアクションです。Socket のオブジェクトが非アクティブでも実行されます。 |

メニュートグルを持つ Socket は、1つにつき同期パラメータを1つ使います（Legacy Mode の項目も同期パラメータを使います）。アバター全体の同期パラメータが上限を超えると、アップロードできません。VRCFury 本体には上限を超えたときに自動で圧縮する機能がありますが、SPS for NDMF にはありません。上限を超えた場合は、メニューに出す Socket を減らすか、パラメータを圧縮する機能を持つ他のツールを使ってください。

### 同時に有効化できる Socket の数（版差）

| バージョン | 同時に有効化できる Socket の数 |
|---|---|
| SPS1（0.1.x） | Plug 側が Unity の点光源（頂点ライト）を使って Socket の位置を検出する方式のため、1つのメッシュが同時に認識できる Socket の数に実質的な上限があります。そのため、メニュートグルを持つ Socket が2個以上ある場合は既定で「どれか1つを ON にすると他が自動的に OFF になる」排他制御が働きます。この制約を外す **Dual Mode** というトグルもありますが、同時に ON にできるのは最大2個までで、有効にすると強い警告文が表示されます。自分にしか見えない **Stealth Mode** が ON の間は、この排他制御は働きません。 |
| SPS2（〜1.1442.x） | レガシー互換をオンにした Socket は、メニューの Legacy Compatibility がオンの間、どれか1つを ON にすると他が自動的に OFF になります。それ以外は実質無制限です。 |
| SPS3（1.1551.0〜） | メニューの **Legacy Mode** がオンの間は、どれか1つを ON にすると他が自動的に OFF になります。Legacy Mode をオフにすれば実質無制限です。 |

## Depth Animations（深度アニメーション）

Depth Animations は、Plug がこの Socket にどれくらい近づいているか・挿入されているかに応じて、任意のアニメーションを連続的に駆動できる機能です。**Enable Depth Animations** をオンにすると、リストに1つ以上の設定を追加できます（複数登録可）。それぞれで次の項目を設定します。

| 設定 | 内容 |
|---|---|
| Actions（Action Set） | 深度に応じて駆動したい内容です。アニメーションクリップを1本指定することも、ブレンドシェイプ・オブジェクトの表示切り替え・マテリアル切り替えなどのアクションを組み合わせて指定することもできます。 |
| Activation distance | アニメーションを「開始する距離」と「最大になる距離」を、-1〜3 の範囲のスライダーで指定します（値の意味は下表を参照）。スライダーで指定した「近い側（挿入が進んだ側）」の距離でアニメーションが最大になり、「遠い側」の距離で完全にオフになります。単一のアニメーションクリップを指定した場合は、クリップの再生位置そのものが深度に連動します。 |
| Range Units | 距離の単位です。**Local**（アバターの拡大縮小スケールを1とした相対距離、アバターのサイズを変えても見た目の閾値が変わりません）、**Meters**（実距離、メートル単位）、**Plug Lengths**（相手 Plug の長さを1とした相対距離）から選べます。 |
| Allow Self / Allow Others | 自分のアバターの Plug（Allow Self）と、他のアバターの Plug（Allow Others）のどちらでこのアニメーションを動かすかです。両方オフにすると、この項目は使われません。 |
| Smoothing Seconds | 目標の深度へアニメーションが滑らかに追従するまでの、おおよその秒数です。値が大きいほどゆっくり追従します（フレームレートに依存するため、高FPS環境ほど速く滑らかに追従します）。 |
| Reverse clip (Deprecated, DO NOT USE) | クリップの再生方向を反転します。使わないでください。 |
| Weight by local plug radius | オンにすると、相手の Plug の平均の太さ（Socket のローカル単位）に応じてアニメーションの強さを変えます。**Local plug radius for zero / full weight** で、強さが 0 になる太さと最大になる太さを指定します。 |

Activation distance の値の意味：

| 値 | 意味 |
|---|---|
| 負の値（例: -1） | Socket の入口より奥、つまり挿入が進んだ状態 |
| 0 | Plug の先端がちょうど Socket の入口にある状態 |
| 正の値（例: 3） | Plug の先端が Socket の入口から離れている状態 |

距離を常時測定し、その値をなめらかにアニメーションへ反映し続ける仕組みです。典型的な使い道としては、挿入の深さに応じてブレンドシェイプの値を連続的に変化させたり、専用のアニメーションクリップを深度に連動して再生させたりする用途があります。

### アクションの注意点

Actions に指定できるアクションのうち、次のものは動作に制約があります。[Additional Actions While Menu Item is Active](#メニュートグル)・[Plug Entry Radius Animations](#plug-entry-radius-animations) と、[Plug](/spsndmf/plug/) の Depth Animations / Post-Bake Actions でも同じです。

- **Disable Hand Controls** と **World Drop** は、SPS for NDMF では効きません。設定されていると、ビルド時に NDMF Console へ警告が表示されます。
- **Disable Blinking** と **Disable Visemes** は、アクションが有効な間だけまばたき・口の動きを止め、終わると通常のトラッキングに戻します。アバター側で目や口のトラッキングを別に切り替えている場合、アクションが終わった時点でその設定は上書きされます。
- 体の動き（Humanoid のポーズ）を含むアニメーションクリップも同じで、アクションが終わると頭・手足・指のトラッキングを通常に戻します。
- アクションで動かすもの（オブジェクトの表示、ブレンドシェイプなど）を、Modular Avatar の Merge Blend Tree でも動かしている場合、Merge Blend Tree 側の値は効きません。SPS が、アクションで動かすものの初期値を常に書き込んでいるためです。両方から動かしたいものは、Merge Blend Tree ではなく Merge Animator で動かしてください。

:::caution
アバターの読み込み直後からアクションが有効になっている場合（メニューの状態を保存している Socket を ON のままにしていた場合など）、まばたき・口の動きを止める指定が効かないことがあります。その場合は、Socket を一度 OFF にしてから ON にし直してください。
:::

## Plug Entry Radius Animations

**Enable Plug Entry Radius Animations** をオンにすると、Socket の入口での相手の Plug の太さに応じて、アニメーションを連続的に駆動できます。太い Plug ほど入口を大きく開く、といった用途に使います。

| 設定 | 内容 |
|---|---|
| Actions（Action Set） | 太さに応じて駆動したい内容です。Depth Animations と同じです。 |
| Plug entry radius | アニメーションが 0 になる太さと、最大になる太さを、0〜0.5 の範囲のスライダーで指定します。 |
| Range Units | 太さの単位です。**Local** か **Meters** から選べます。 |
| Allow Self / Allow Others | Depth Animations と同じです。 |
| Smoothing Seconds | Depth Animations と同じです。 |

## OGB Haptics

**ID sent to OGB** は、対応する触覚（ハプティクス）デバイス連携アプリへ送信する識別名です。

**Enable OGB Haptics** は PC 全体の設定の表示で、ここでは変更できません。触覚アプリを使わない場合にオフにできます。詳しくは [OGB Haptics（触覚アプリ連携）](/spsndmf/ogb-haptics/) を参照してください。

## Channels

この Socket に向かえる Plug を絞り込む設定です。Plug と Socket が同じチャンネルを持つときだけ反応します。

| 設定 | 内容 |
|---|---|
| カスタムチャンネル | **Add Custom Channel** で、自分で決めた名前のチャンネルを 2 つまで追加できます。名前には英小文字・数字・`_` が使えます。チャンネルごとに、自分のアバターの Plug（**Allow Self**）と他のアバターの Plug（**Allow Others**）のどちらを対象にするかを選べます。 |
| Include Public SPS Channel | どのアバターも共通で持つ公開チャンネルを含めるかどうかです。既定でオンです。オフにすると、ほとんどの Plug がこの Socket に向かわなくなります。 |

その下の **Final channel list** に、最終的に使われるチャンネルが表示されます。

## Deprecated Options

折りたたまれた **Deprecated Options** には、旧バージョンとの互換用に残っている非推奨の項目があります。

| 設定 | 内容 |
|---|---|
| Plug Length (meters) / Plug Radius (meters) | 挿入されている Plug の長さ・太さを、メートル単位でアバターパラメーターに書き出します。 |
| Position / Rotation | Socket の位置・向きを手動で調整するための項目です。オブジェクト自体を動かしてください。 |
