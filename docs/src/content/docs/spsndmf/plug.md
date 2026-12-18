---
title: Plug
sidebar:
  order: 4
---

Plug は、SPS の中で Socket に向かって曲がっていく側のコンポーネントです。[SPS for NDMF が実際にビルド処理の対象とする](/spsndmf/overview/)2つのコンポーネントのうちの1つです。

このページは SPS3（1.1551.0 以降）のインスペクターに沿って説明します。SPS1・SPS2 から変わった点は、それぞれの項目に書いています。

:::note
アバターや衣装のプレハブに付いている Plug は、既定ではシーン上で編集できません。編集できるようにする方法は [プレハブの中の Socket / Plug を編集する](/spsndmf/prefab-instances/) を参照してください。
:::

## これは何か

Plug（旧称 Penetrator）は、挿入する側の部位（ペニスなど）のメッシュに取り付けて使うコンポーネントです。取り付けたメッシュは、近くに Socket があるとその方向へ滑らかに変形し、Socket が無い状態や範囲外にいる間は通常のモデリングされた形状のまま表示されます。

:::note
SPS1（0.1.x）系を使う場合は、正しく動作させるために VRChat 側の追加設定が必要です。詳しくは [SPS1 の詳細](/details/sps1/#動作に必要な-vrchat-側の設定) を参照してください。
:::

## メッシュとサイズ

| 設定 | 内容 |
|---|---|
| Automatically find mesh | 対象のメッシュ（レンダラー）を自動検出するかどうかです。オフにすると対象レンダラーを手動で指定できます。 |
| Detect length from mesh / Length | Plug の長さを自動計測するかどうかです。オフの場合は数値で直接指定します。 |
| Detect radius from mesh / Radius | Plug の太さを自動計測するかどうかです。オフの場合は数値で直接指定します。 |
| Automatically mask using bone weights | スキンメッシュのボーンウェイトをもとに、変形させる範囲を自動的に絞り込みます。 |
| Optional additional texture mask | テクスチャを使って、変形させない・長さ計算に使わない範囲を追加で指定できます。 |

## 変形の設定（Deformation）

**Enable Deformation**（既定でオン）は、SPS による変形を有効にするかどうかのメインスイッチです。オンにすると以下の設定が表示されます。

| 設定 | 内容 |
|---|---|
| Deformation Active (Animatable) | SPS2 までの表示名は Animated Toggle で、働きは同じです。SPS の変形そのものを、アニメーションクリップで ON / OFF できるようにする設定です。特定の状況で変形を止めたい場合に使います。インスペクター上はチェックボックスですが、実体は数値（0=オフ、1=オン）を持つフィールドで、アニメーションクリップから直接この値を操作できます。他のトグルなどのアクションと組み合わせて操作したい場合は、共通のアクション種別である「Enable SPS」を使うと、対象の Plug を指定するだけで ON / OFF 用のクリップを自動生成できます。 |
| Auto-Rig | ボーンの無い静止したメッシュに対して、自動的にボーンと PhysBone を追加し、揺れを付けます。 |
| Post-Bake Actions | 変形計算の基準になる「まっすぐな姿勢」を確定させたあとに、見た目のポーズを調整するためのアクションを追加できます。 |
| Animated blendshapes to keep while deforming | 通常、SPS の変形中はメッシュのブレンドシェイプの値がベイク時点（エディタ上で見えている見た目）の値に固定されます。変形中も表情アニメーションなどで動かし続けたいブレンドシェイプがある場合、ここに名前を最大16個まで登録すると、そのブレンドシェイプだけは変形中も他のアニメーションから動かせるようになります。 |

SPS2 までにあった **Allow Hole Overrun**（Hole に最後まで挿入されたとき、わずかにめり込ませて見た目の破綻を防ぐ設定）は、SPS3 にはありません。

:::caution[SPS2 まで]
SPS2 までは、Plug の GameObject 自体を最初から非表示（非アクティブ）にしておき、メニューなどのアニメーションで表示に切り替える使い方をすると、サイズの自動検出が働かず変形の深さが正しくならないことがあります。Plug の GameObject はアクティブのまま置き、変形を一時的に止めたい場合は Deformation Active (Animatable) を使ってください。

SPS3 では、表示に切り替わった時点で大きさを測るので、この制限はありません。
:::

## 以前の方式の Socket との互換

Plug が以前の方式（SPS2・SPS1・DPS・TPS）の Socket にも向かうかどうかは、Plug ごとではなく、アバター全体の [SPS Options](/spsndmf/sps-options/) の **DPS/TPS/SPS1/SPS2 Sockets**（既定でオン）で決まります。ゲーム内のメニューの Legacy Mode には関係しません。SPS Options でオフにしていると、Plug のインスペクターに警告が表示されます。

以前の方式の Socket への向かい方には、次の制約があります。

- 向かうのは、この Plug の **Include Public SPS Channel** がオンのときだけです。自分で追加したチャンネルは、以前の方式の Socket には伝わらないためです。
- SPS2 の Socket に Guided Path があっても、入口に向かって曲がるだけで、中継地点はたどりません。中継地点の伝え方が SPS2 と SPS3 で違うためです（[以前の方式との互換](/spsndmf/versions/#以前の方式との互換)）。

SPS2 では、Plug ごとの **Include 'Global' SPS1/DPS/TPS Tag**（既定でオン）で決めていました。SPS3 ではアバター全体の設定になり、Plug ごとの値は引き継がれません。

## マテリアルを変更する機能と併用するとき

Modular Avatar の Material Setter / Material Swap や、マテリアルの色・テクスチャなどをビルド時に書き換えるツールで Plug のマテリアルを対象にした場合、その変更は Plug にも反映され、変形もそのまま働きます。

:::caution
SPS は、Plug のマテリアルのシェーダーを、変形に対応したものへビルド時に置き換えます。そのため、次のような使い方をすると Plug は変形しなくなります。

- ビルド時にマテリアルのシェーダーを差し替える機能で、Plug のマテリアルを対象にする
- 複数のマテリアルを1つにまとめる機能で、Plug のマテリアルが別のマテリアルに置き換わる

Plug のマテリアルは、これらの対象から外してください。
:::

Material Setter / Material Swap で Plug に載せるマテリアルにも、DPS / TPS のものではなく通常のシェーダーを使ってください。

## Modular Avatar で Plug を移動するとき

Plug のオブジェクトを Modular Avatar の Bone Proxy や Replace Object で体のボーンへ付ける場合、SPS for NDMF は移動した後の配置に合わせて Plug を処理します。

- **メッシュの検出** — メッシュの自動検出（Automatically find mesh）と、ボーンウェイトによる範囲の絞り込み（Automatically mask using bone weights）は、付け先のボーンを基準に行います。
- **長さ・太さの検出** — Bone Proxy の配置モードが、Plug の位置や向きを付け先に合わせるもの（既定の「子として・ルートに配置」など）の場合、ビルドでは、合わせた後の位置と向きで長さ・太さを測ります。シーン上のギズモは、いま置いてある位置で測った値を表示します。

Plug のメッシュが Plug と一緒に移動する場合（Plug とメッシュが同じプレハブに入っている場合など）は、どこに置いてあっても寸法は変わりません。

:::caution
次の場合、ビルドでも移動する前の配置で測ります。Plug は、あらかじめ付け先のボーンに合わせて置いてください。

- Bone Proxy の「スケールを合わせる」（Match scale）で、Plug の大きさが変わる（位置と向きは合わせた後で測りますが、大きさの変化は入りません）
- Bone Proxy を付けたオブジェクトの中に Merge Armature がある。または、他の Merge Armature が、そのオブジェクトの中のボーンを統合先にしている
:::

## メッシュや大きさを変える機能と併用するとき

SPS for NDMF は、Modular Avatar より先に Plug を処理します（[動作するタイミング](/spsndmf/overview/#動作するタイミング)を参照）。そのため、ビルド時に Plug のメッシュや大きさを変える機能とは、次の制約があります。

- **頂点の削除** — Plug に使うメッシュ（体のメッシュを Plug にしている場合はそのメッシュ）から、ビルド時に常に頂点を削除する設定があると、ビルドがエラー（「SPS Plug のメッシュの頂点が、SPS の処理の後で増減しました」）になります。常にオンの Modular Avatar Shape Changer の Delete などが当てはまります。そのままでは変形が崩れるため、頂点を常に削除する設定を外してください。
- **大きさとブレンドシェイプ** — Modular Avatar の Scale Adjuster で Plug の大きさを変えたり、ビルド時に常に適用されるブレンドシェイプの変更（常にオンの Shape Changer の Set など）で Plug の形を変えたりしても、長さ・太さの自動検出と変形中の形には入りません。変形が始まると、変更前の大きさと形に戻ることがあります。長さ・太さは Detect length from mesh / Detect radius from mesh をオフにして数値で指定すれば合わせられます。形まで合わせたい場合は、変更をあらかじめメッシュに反映しておいてください。
- **Auto-Rig** — Auto-Rig をオンにした Plug のメッシュが Mesh Renderer の場合、SPS はビルド時にそれを Skinned Mesh Renderer に作り直します。そのため、他のツールでこの Mesh Renderer を直接指定している設定は、効かないことがあります。その設定を使いたい場合は、Auto-Rig をオフにしてください。

## Depth Animations（深度アニメーション）

Depth Animations は [Socket](/spsndmf/socket/) 側にもある機能で、仕組みは共通です。設定項目の違いは、Plug 側にだけ **Allow Hole / Allow Ring** があり、Socket 側にだけ **Weight by local plug radius** があることです。アクションの種類によっては効かないものがあります（[アクションの注意点](/spsndmf/socket/#アクションの注意点)を参照。Post-Bake Actions も同じです）。Plug 側では「この Plug がどこかの Socket にどれくらい近づいているか・挿入されているか」を基準にアニメーションを駆動します。**Enable Depth Animations** をオンにすると、リストに1つ以上の設定を追加できます（複数登録可）。それぞれで次の項目を設定します。

| 設定 | 内容 |
|---|---|
| Actions（Action Set） | 深度に応じて駆動したい内容です。アニメーションクリップを1本指定することも、ブレンドシェイプ・オブジェクトの表示切り替え・マテリアル切り替えなどのアクションを組み合わせて指定することもできます。 |
| Activation distance | アニメーションを「開始する距離」と「最大になる距離」を、-1〜3 の範囲のスライダーで指定します（値の意味は下表を参照）。スライダーで指定した「近い側（挿入が進んだ側）」の距離でアニメーションが最大になり、「遠い側」の距離で完全にオフになります。単一のアニメーションクリップを指定した場合は、クリップの再生位置そのものが深度に連動します。 |
| Range Units | 距離の単位です。**Local**（アバターの拡大縮小スケールを1とした相対距離、アバターのサイズを変えても見た目の閾値が変わりません）、**Meters**（実距離、メートル単位）、**Plug Lengths**（この Plug 自身の長さを1とした相対距離。SPS2 までの表示名は Plugs）から選べます。新しく追加した項目は Local になります。 |
| Allow Self / Allow Others | 自分のアバターの Socket（Allow Self）と、他のアバターの Socket（Allow Others）のどちらでこのアニメーションを動かすかです（既定でどちらもオン）。両方オフにすると、この項目は使われません。 |
| Allow Hole / Allow Ring | Hole の Socket（Allow Hole）と、Ring の Socket（Allow Ring）のどちらでこのアニメーションを動かすかです（既定でどちらもオン）。両方オフにすると、この項目は使われません。SPS3 で追加された設定です。 |
| Smoothing Seconds | 目標の深度へアニメーションが滑らかに追従するまでの、おおよその秒数です。値が大きいほどゆっくり追従します。 |
| Reverse clip (Deprecated, DO NOT USE) | クリップの再生方向を反転します。使わないでください。SPS2 までの表示名は Reverse clip (unusual) です。 |

SPS2 までは、Allow Self / Allow Others の代わりに **Allow avatar to trigger its own animation?**（既定でオフ）がありました。これは Allow Self にあたります。SPS2 までは、他のアバターの Socket は常に対象でした。

Activation distance の値の意味：

| 値 | 意味 |
|---|---|
| 負の値（例: -1） | Socket の入口より奥、つまり挿入が進んだ状態 |
| 0 | Plug の先端がちょうど Socket の入口にある状態 |
| 正の値（例: 3） | Plug の先端が Socket の入口から離れている状態 |

距離を常時測定し、その値をなめらかにアニメーションへ反映し続ける仕組みです。典型的な使い道としては、挿入の深さに応じてブレンドシェイプの値を連続的に変化させたり、専用のアニメーションクリップを深度に連動して再生させたりする用途があります。

## Channels

この Plug がどの Socket に向かうかを絞り込む設定です。Plug と Socket が同じチャンネルを持つときだけ反応します。

| 設定 | 内容 |
|---|---|
| カスタムチャンネル | **Add Custom Channel** で、自分で決めた名前のチャンネルを 2 つまで追加できます。名前には英小文字・数字・`_` が使えます。チャンネルごとに、自分のアバターの Socket（**Allow Self**）と他のアバターの Socket（**Allow Others**）のどちらを対象にするかを選べます。hips・hand など、Socket が部位に応じて自動で持つチャンネル（Socket の Final channel list に表示されます）と同じ名前にすると、その部位にある Socket にも向かいます。 |
| Include Public SPS Channel | どのアバターも共通で持つ公開チャンネルを含めるかどうかです。既定でオンで、ほとんどの Socket が対象になります。オフにすると、チャンネルが一致する SPS3 の Socket にしか向かわなくなります。以前の方式の Socket にも向かいません。カスタムチャンネル（Allow Self か Allow Others がオンのもの）が 1 つも無いと、ビルドがエラーになります。 |
| Exclude own hip sockets if plug is on hips | この Plug が腰にあるとき、公開チャンネルでは自分の腰の Socket に向かわないようにします（既定でオン）。同じカスタムチャンネルを持つ腰の Socket には向かいます。Include Public SPS Channel がオンのときだけ表示されます。 |

その下の **Final channel list** に、最終的に使われるチャンネルが表示されます。

SPS2 では、チャンネルの代わりにタグで絞り込んでいました。SPS2 の設定との対応は次のとおりです。

| SPS2 | SPS3 |
|---|---|
| Include Tags | カスタムチャンネル |
| Exclude Tags | 無し（除外の指定はできません） |
| Include 'Global' SPS2 Tag | Include Public SPS Channel |
| Exclude sockets on own Hips | Exclude own hip sockets if plug is on hips。SPS2 では、'Global' SPS2 Tag がオンの自分の腰の Socket には、タグが一致しても向かいませんでした。SPS3 ではカスタムチャンネルが一致すれば向かいます。また SPS3 では、太もも・背骨・胸にある Plug / Socket も腰と同じに扱います。 |

SPS1 に絞り込みはなく、範囲内で最も近い有効な Socket に向かいます。既存のアバターを上げたときにタグがどう変換されるかは [SPS2 から SPS3 へ上げるとき](/spsndmf/upgrade-sps3/) を参照してください。

## OGB Haptics

**ID sent to OGB** は、対応する触覚（ハプティクス）デバイス連携アプリへ送信する識別名です。

**Enable OGB Haptics** は PC 全体の設定の表示で、ここでは変更できません。触覚アプリを使わない場合にオフにできます。詳しくは [OGB Haptics（触覚アプリ連携）](/spsndmf/ogb-haptics/) を参照してください。

## Deprecated Options

折りたたまれた **Deprecated Options**（SPS2 までの見出しは Advanced Plug Options）には、旧バージョンとの互換用に残っている非推奨の項目があります。新しく設定する必要はありません。

| 設定 | 内容 |
|---|---|
| Position / Rotation | Plug の位置・向きを手動で指定します。オブジェクト自体を動かしてください。 |
| Length and radius are in world-space meters | 長さ・太さを実際のメートルで指定します。エディタ上で Plug の大きさを変えると合わなくなります。 |
| Use legacy renderer search | 以前の方法でメッシュを探します。 |

SPS2 までここにあった **Add legacy DPS tip light** は、[SPS Options](/spsndmf/sps-options/) の **DPS Socket Animations** に移りました。
