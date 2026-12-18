---
title: SPS1・SPS2・SPS3
sidebar:
  order: 3
---

SPS には **SPS1**・**SPS2**・**SPS3** の 3 つの世代があります。どれが動くかは、インストールした SPS for NDMF のバージョンで決まります。

| 世代 | SPS for NDMF のバージョン | 相当する VRCFury のバージョン | Socket の位置の伝え方 |
|---|---|---|---|
| SPS1 | 0.1.x | 〜 1.1348.0 | Unity の点光源 |
| SPS2 | 1.x のうち 1.1442.x まで | 1.1349.0 〜 1.1442.0 | 共有テクスチャを介したシェーダー間の受け渡し |
| SPS3 | 1.1551.0 以降 | 1.1443.0 以降 | VRChat の Contacts |

「相当する VRCFury のバージョン」は、その世代の SPS が入っていた VRCFury のバージョンの範囲です。既存の VRCFury アバターを移行する場合は、そのアバターが使っていた VRCFury のバージョンが、どの世代に合わせればよいかの目安になります。

1.x のバージョン番号は、同梱している VRCFury のバージョンと同じ番号です（例：1.1551.0）。SPS for NDMF 独自の修正では、パッチ番号だけが上がります（1.1551.1、1.1551.2 …）。

## どれを使うか

新しく導入するなら **SPS3（1.1551.0 以降）** を選んでください。SPS3 には VRChat SDK 3.10.6 以降が必要です（[インストール](/guides/install/)）。

SPS1（0.1.x）と SPS2（1.1442.x まで）も引き続き公開しています。その世代を前提にした既存のアバター・アセットとの互換性が必要な場合は、そちらを利用できます。SPS2 から SPS3 に上げるときに変わる点は [SPS2 から SPS3 へ上げるとき](/spsndmf/upgrade-sps3/) にまとめています。

## 違い

SPS より前から使われている同種の仕組みである **DPS**・**TPS** も含めて比べると、次のようになります。DPS と SPS1 は、どちらも Unity の点光源で Socket の位置を伝えます。SPS2 と SPS3 は、SPS 同士の位置の伝達に Unity のライトを使いません。

| 観点 | DPS | SPS1（0.1.x） | SPS2（〜1.1442.x） | SPS3（1.1551.0〜） |
|---|---|---|---|---|
| Socket の位置の伝え方 | Unity の点光源 | DPS と同じ | 共有テクスチャを介したシェーダー間の受け渡し | VRChat の Contacts |
| 同時に有効化できる Socket の数 | 実質1個 | 実質1個（メニューが自動で1個に絞る。Dual Mode で外せるが、2個までにするようメニューが警告） | 実質無制限。ただしメニューの Legacy Compatibility がオンの間は、Enable Legacy Compatibility がオンの Socket どうしで1個（Stealth Mode の間を除く） | 実質無制限。ただしメニューの Legacy Mode がオンの間は、メニューにあるすべての Socket で1個 |
| 対象の絞り込み | 無し | 無し | タグ（Include / Exclude Tags） | チャンネル（Channels）。SPS2 のタグを置き換えたもので、Exclude Tags にあたる指定は無い |
| 挿入経路 | Socket 1つへ向かう単純な変形のみ | DPS と同じ | Guided Path（中継地点3つまで）による複数段の経路指定に対応。接線（Tangent）を調整できる | Guided Path（中継地点4つまで）による複数段の経路指定に対応。接線の調整は無い |
| Guided Path が働く組み合わせ | — | — | SPS2 の Plug と SPS2 の Socket | SPS3 の Plug と SPS3 の Socket |
| 挿入時の Socket 側の変形 | あるが設定が複雑（Point Light 式） | ある（Contact 式・Depth Animations） | SPS1 と同じ | ある（Contact 式・Depth Animations。加えて、Plug の太さに応じた Plug Entry Radius Animations） |
| Radius Offset | 無し | 無し | あり（Plug の太さ分だけ、Plug の向かう先をずらす。Socket ごとに1つ） | あり（働きは SPS2 と同じ。Socket の入口と中継地点ごとに設定でき、ずらす量に上限も付けられる） |
| 提供元 | Raliv | VRCFury（SPS） | VRCFury（SPS） | VRCFury（SPS） |

表の「同時に有効化できる Socket の数」にある SPS2 の **Legacy Compatibility** と SPS3 の **Legacy Mode** は、名前が違うだけで同じ役割の、ゲーム内メニューの項目です。以前の方式の Plug に自分の Socket を見つけさせるための点光源を、点けるか消すかを切り替えます。どちらも既定でオンで、オンの間は Socket を1つ ON にすると他の Socket が OFF になります。点光源を目印にする以前の方式の Plug は、点光源を出している Socket が近くに複数あると、正しく見分けられないためです（理由は次の節）。違うのは OFF にされる Socket の範囲です。

- **SPS2**: Socket ごとの **Enable Legacy Compatibility**（既定でオン）がオンの Socket だけです。オフにした Socket は、他の Socket と同時に ON にできます。
- **SPS3**: メニューにあるすべての Socket です。点光源を出すかどうかは Socket ごとには選べず、アバター全体で1つの設定になりました（[SPS Options](/spsndmf/sps-options/)）。

それぞれの詳しい動作の仕組みは [SPS1 の詳細](/details/sps1/)・[SPS2 の詳細](/details/sps2/)・[SPS3 の詳細](/details/sps3/) を参照してください。設定項目は [Plug](/spsndmf/plug/)・[Socket](/spsndmf/socket/) の各ページにあります。

## SPS1 / DPS 特有の制限: 同時に扱える Socket は実質1個まで

上の表の「同時に有効化できる Socket の数」の背景には、DPS と SPS1 が使う Unity の点光源の仕様上の制約があります。**1つのメッシュが同時に認識できる光源は最大4つまで**で、Socket 1つがこのうち複数を使うため、近くに Socket が複数あったり現実の照明などの光源が多いと、Plug 側から認識できない Socket が出てきます。正しく動作させるには、VRChat 側のライト設定（**Pixel Light Count** を High にする等）も必要です。

SPS2 と SPS3 は、SPS 同士の位置の伝達にこの点光源方式を使わないため、これらの制限はありません（同時数は実質無制限で、ライト設定にも依存しません）。ただし、以前の方式の Plug のために点光源を点けている間（SPS2 の Legacy Compatibility、SPS3 の Legacy Mode がオンの間）は、上で説明したとおり Socket を1つずつしか ON にできません。

## SPS1 特有の制限: Contacts の多さによる不具合

SPS1 は、**近くの Socket を探す検出処理**などに **VRChat の Contacts** を多く使います。アバター上の Contacts が多くなると、VRChat 側の不具合により Contacts が正しく機能せず、近くに Socket があっても検出できず変形が発生しないなど、SPS がしばしば動作しないことがあります。

SPS2 では、この Socket の検出を Contacts ではなく[共有テクスチャを介したシェーダー間のやり取り](/details/sps2/)で行うようになったため、Contacts の使用数が大幅に減りました。SPS2 で残る Contacts は、Depth Animations（挿入の深さでアニメーションを駆動）・以前の方式との互換・触覚通知（OGB。触覚対応アプリ向けの接触通知で、OSC 経由でアプリが受け取ります）といった用途に限られ、この問題が起きにくくなっています。

SPS3 は、Socket の位置の伝達そのものに Contacts を使います（[SPS3 の詳細](/details/sps3/)）。そのため Contacts の数は SPS2 より多くなります。パフォーマンスランクに数えられる数は SPS1 と同じくらいで、通常のプレイで同時に有効になる数は SPS1 のおよそ半分です（数は下の「リソース消費とパフォーマンスランク」を参照）。

## 以前の方式との互換

SPS2 と SPS3 は、自分より前の方式のアバターとも反応できます。ここでいう「以前の方式」は、SPS2 にとっては SPS1・DPS・TPS、SPS3 にとっては SPS2・SPS1・DPS・TPS です。SPS1 は DPS と同じ点光源方式なので、DPS・TPS とはそのまま反応します。

世代の違う相手とのやり取りには、Socket が出す点光源と、位置を知らせる Contacts を使います。組み合わせごとに必要な設定は次のとおりです。

| 組み合わせ | SPS2 での設定 | SPS3 での設定 |
|---|---|---|
| 相手の以前の方式の Plug が、自分の Socket に向かって曲がる | Socket ごとの **Enable Legacy Compatibility**（既定でオン）をオンにし、ゲーム内のメニューで **Legacy Compatibility**（既定でオン）をオンにする | SPS Options の **DPS/TPS/SPS1/SPS2 Plugs**（既定でオン）をオンにし、ゲーム内のメニューで **Legacy Mode**（既定でオン）をオンにする |
| 自分の Plug が、相手の以前の方式の Socket に向かって曲がる | Plug ごとの **Include 'Global' SPS1/DPS/TPS Tag**（既定でオン）をオンにする | SPS Options の **DPS/TPS/SPS1/SPS2 Sockets**（既定でオン）をオンにする |
| 相手の TPS の Plug のアニメーションを、自分の Socket で動かす | 設定は不要（Socket がメニューで ON の間は働く。Stealth Mode の間を除く） | SPS Options の **TPS Plug Animations**（既定でオフ）と **DPS/TPS/SPS1/SPS2 Plugs** をオンにし、Legacy Mode をオンにする |
| 相手の DPS の Socket のアニメーションを、自分の Plug で動かす | Plug ごとの **Add legacy DPS tip light**（既定でオフ）をオンにし、ゲーム内のメニューで **DPS Tip Light** をオンにする | SPS Options の **DPS Socket Animations**（既定でオフ）と **DPS/TPS/SPS1/SPS2 Sockets** をオンにし、Legacy Mode をオンにする |

SPS2 では Plug / Socket ごとにあった設定が、SPS3 ではアバター全体で1つの [SPS Options](/spsndmf/sps-options/) にまとまりました。SPS Options を付けていないときは、上の表の既定の設定で動きます。

同じ世代どうし（SPS2 と SPS2、SPS3 と SPS3）は、これらの設定に関係なく反応します。

以前の方式の相手とは、次のものは伝わりません。

- **Guided Path（中継地点）**: SPS2 にも SPS3 にもありますが、世代をまたぐと伝わりません。中継地点の位置を、SPS2 は共有テクスチャで、SPS3 は Contacts で伝えるので、相手の世代が違うと読み取れないためです。世代をまたいで伝わるのは Socket の入口（位置・向き・種類）だけです。SPS3 の Socket に SPS2 の Plug を入れても、SPS2 の Socket に SPS3 の Plug を入れても、Plug は入口に向かって曲がるだけで、中継地点はたどりません。
- **絞り込み**: SPS3 が以前の方式とやり取りできるのは、どのアバターも共通で持つ公開チャンネル（**Include Public SPS Channel**）だけです。自分で追加したチャンネルは、以前の方式の相手には伝わりません。

## リソース消費とパフォーマンスランク

Plug / Socket の数に応じて、次のようなリソースが生成されます（**S** = Socket の数、**P** = Plug の数）。どの列も、Depth Animations と Guided Path を使わない既定の設定でのおおよその目安で、実際の数は設定により増減します。以下ではまず、これらの生成される総数を見たあと、実行中に実際に有効になる数へと話を進めます（総数と有効数は、後述のとおり SPS2 と SPS3 では一致しません）。

| リソース | DPS | SPS1 | SPS2 | SPS3 |
|---|---|---|---|---|
| Unity のライト（Point Light） | 2S ＋ P | 2S | 2S（以前の方式向けの点光源を出さない設定にすると 0） | 2S（以前の方式向けの点光源を出さない設定にすると 0） |
| VRChat Contacts（Sender ＋ Receiver）の生成総数 | 0（使わない） | 約 6〜14S ＋ 18P | 約 6〜13S ＋ 12P | 約 3〜6S ＋ 13P ＋ 2〜3 |
| うちパフォーマンスランクに数えられる数 | 0 | 2〜3S ＋ 10P | 2S ＋ 4P | S ＋ 10P ＋ 1〜2 |
| Mesh Renderer | 0 | 0 | S ＋ P | 0 |
| マテリアルスロット | 0 | 0 | 2S ＋ 2P | 0 |

この表の数は**生成される総数**です。たとえば SPS2 の Plug 側 Contacts は 12 個生成されますが、そのうち触覚通知（OGB）用の 8 個は既定で無効なため、実際に稼働時に有効なのは 4 個だけです。SPS3 も Plug 側は同じしくみで、13 個のうち触覚通知用の 3 個は既定で無効です。SPS1 にはこのような無効化のしくみが無いため、Plug 側は生成数がそのまま有効数になります。実際に有効な数の詳しい内訳は、このあとの「実際の干渉は『同時に有効な Contacts の数』で決まる」を参照してください。

- **ライト**: DPS は Socket に加えて Plug にもライトを出すため、最も多くのライトを使います。SPS1 は Socket のみです。DPS と SPS1 のライトは、位置を伝える手段そのものです。SPS2 と SPS3 のライトは、以前の方式の Plug に自分の Socket を見つけさせるためだけのもので、既定では SPS1 と同じ数ですが、0 にできます。SPS2 では Socket ごとの **Enable Legacy Compatibility** を、SPS3 では SPS Options の **DPS/TPS/SPS1/SPS2 Plugs** をオフにしてビルドします。ゲーム内のメニュー（SPS2 の Legacy Compatibility、SPS3 の Legacy Mode）をオフにしてもライトは消えますが、パフォーマンスランクはアバターに含まれている数で計算されるので、ランクは変わりません。また、SPS1・SPS2・SPS3 のどれでも、DPS の Socket のアニメーションを動かす設定（SPS1・SPS2 は Plug の **Add legacy DPS tip light**、SPS3 は SPS Options の **DPS Socket Animations**。どれも既定でオフ）をオンにすると、Plug 1つにつきライトが1個増えます。
- **Contacts**: DPS は Contacts を使いません（点光源ベース）。SPS1・SPS2 は触覚通知や検出のために、SPS3 はそれに加えて位置の伝達のために Contacts を使います。
  - **SPS1・SPS2**: Socket 側の幅（6〜13）は、ハンドタッチゾーンや触覚通知（OGB）の有無で変わります。SPS1 では、Auto の対象になる Socket が 2 個以上あると、その Socket ごとに Auto 選択用の Receiver が 1 個加わります（ランクに数えられます）。Plug 側は SPS1 が 18、SPS2 が 12 で、SPS2 は検出用の Contacts を共有テクスチャ方式へ移したぶん減っています（触覚通知や検出 Sender は両世代で共通のため、Contacts が完全に無くなるわけではありません）。
  - **SPS3**: Plug 側の 13 は、位置の伝達と測定の 8、以前の方式の Socket 向けの 2（**DPS/TPS/SPS1/SPS2 Sockets** をオフにすると無くなる）、触覚通知の 3 です。Socket 側の幅（3〜6）は、位置の発信 1 と触覚通知の 2〜5 です。触覚通知は深さを測る 2 個が基本で、腰にある Hole の Socket では手で触れたとき用の 2 個が、腰の前側にある Socket ではさらに 1 個が加わります。「＋ 2〜3」はアバターに 1 つずつ作られるもので、Plug があるときの大きさ測定用の Sender と、Auto の対象になる Socket があるときの Auto 選択用の Receiver です。腰に付けた Plug（変形あり）があると、足の付け根の間隔を測る Receiver が 1 個加わります（ランクに数えられます）。Guided Path の中継地点 1 つごとに Socket 側が 1 個増えます。
  - **ランクに数えられる数**: 触覚通知（OGB）の Receiver は Local Only で作られ、VRChat はこれをパフォーマンスランクに数えません。そのためランクに効く数は生成総数より少なく、基本的な使い方では SPS1 が 2〜3S ＋ 10P、SPS2 が 2S ＋ 4P、SPS3 が S ＋ 10P ＋ 1〜2 です。
  - それぞれの内訳は [SPS1 の詳細](/details/sps1/)・[SPS2 の詳細](/details/sps2/)・[SPS3 の詳細](/details/sps3/#使用する-contacts) を参照してください。Socket に Depth Animations を設定すると、どの世代でも Contacts はさらに増えます（SPS1・SPS2 は Plug に設定しても増えます）。SPS3 は Plug Entry Radius Animations・**TPS Plug Animations** を使う場合と、Plug のメッシュ（レンダラー）の数が多い場合にも増えます。
- **Mesh Renderer / マテリアルスロット**: SPS2 は Socket・Plug ごとに専用の Mesh Renderer（マテリアル2スロット）を1つ追加します。DPS・SPS1・SPS3 にはこれがありません（既存マテリアルのシェーダーを差し替えるだけでスロット数は変わりません）。
- **VRAM**: SPS2 が位置伝達に使う共有テクスチャは、実行時にシェーダー間でデータを受け渡すための一時的なもので、アバターに保存されるテクスチャ（画像アセット）ではありません。追加のマーカー/リゾルバのマテリアルもテクスチャを参照しません。そのため、パフォーマンスランクの Texture VRAM には計上されません。DPS・SPS1・SPS3 は、位置の伝達にテクスチャを使いません。

### パフォーマンスランクへの影響

VRChat のアバターパフォーマンスランクは、これらのリソースの量で決まります（具体的な閾値は VRChat 側の仕様によります）。

- **Contacts** は Avatar Dynamics（コンタクト数）に数えられます。ただし Local Only の Receiver（触覚通知（OGB）用、SPS2・SPS3 では Auto 選択用も）は数えられません（[VRChat 公式ドキュメント](https://creators.vrchat.com/common-components/contacts/#filtering)）。数えられるのは Sender と、SPS1 では SPS Plus・スケール補正・Auto 選択の Receiver、SPS3 では Socket の位置や経路を受け取る Receiver と大きさを測る Receiver、どの世代でも Depth Animations の Receiver です。SPS1 と SPS3 は Plug 1 個あたり 10 個、SPS2 は Plug 1 個あたり 4 個がランクに効きます。SPS1 は前述の不具合も起きやすくなります。
- **ライト** は描画（Lights）の統計に数えられます。DPS が最も多く使います。
- **マテリアルスロット・Mesh Renderer** はそれぞれの統計に数えられます。これらが Socket・Plug ごとに増えるのは SPS2 だけです。
- **Constraint** は、どの世代の SPS も使います。既定の設定で、SPS1・SPS2 は Plug・Socket 1つにつき 1 個、SPS3 は 2 個です。このほかに SPS2・SPS3 は、Auto 選択と大きさの測定のために、アバター全体で 2〜3 個使います。

つまり SPS2 は、SPS1 に対して「Contacts を減らす代わりに、Mesh Renderer とマテリアルスロットが増える」という置き換えの関係にあります。SPS3 は SPS2 に対してその逆で、Mesh Renderer とマテリアルスロットが増えなくなる代わりに、ランクに数えられる Contacts が SPS1 と同じくらいまで増えます。どのリソースがランクに効くかは、アバターの他の要素とあわせて決まります。

### 実際の干渉は「同時に有効な Contacts の数」で決まる

他のアバターとの干渉のしやすさは、生成された Contacts の総数よりも、**実行時に同時に有効になっている Contacts の数**とその**大きさ**（半径）で決まります。通常のプレイ（OSC 触覚アプリを起動せず、Auto はオフ）で同時に有効な数は、おおよそ次のとおりです。

| 世代 | 同時に有効な数（おおよそ） | Plug 1・ON の Socket 1 のとき |
|---|---|---|
| SPS1 | 18 ×（Plug 数）＋ 6〜13 ×（ON の Socket 数） | 約 24〜31 個 |
| SPS2 | 4 ×（Plug 数）＋ 2 ×（ON の Socket 数）＋ 0〜1 | 約 6 個 |
| SPS3 | 7〜9 ×（Plug 数）＋ 3 ×（ON の Socket 数）＋ 1〜2 | 約 11〜14 個 |

SPS3 の Plug の幅（7〜9）は、近くに Socket があるかどうかで変わります。近くに Socket が無い間は 7 個で、Socket が近づくと、いちばん近い Socket を選ぶ Receiver と、Guided Path を受け取る Receiver が加わります。「＋ 1〜2」の 2 個目は、腰に付けた Plug があるときの Receiver です。

SPS2 の「＋ 0〜1」は Auto 選択用の Receiver で、Auto の対象になる Socket が 2 個以上あると作られ、Auto がオフでも有効です（Local Only）。

- **Socket の Contacts は、メニューでその Socket を ON にしている間だけ有効**になります（SPS1・SPS2・SPS3 共通）。使っていない Socket の Contacts は干渉しません。
- **SPS2 と SPS3 は、触覚通知（OGB）の Receiver を「自分のクライアントで、かつ OSC 触覚アプリを起動している間」だけ有効にするゲートを持ちます**（SPS1 には無い仕組み）。このため、通常のプレイ（OSC アプリ未起動）では OGB の Receiver が無効になり、同時に有効な Contacts は SPS1 より大幅に少なくなります。ただし SPS3 の Socket では、深さを測る 2 個はこのゲートの対象外で、Socket が ON の間は有効です（上の表の「3 ×」は、位置の発信 1 とこの 2 個です）。
- SPS1 の「SPS Plus」の Receiver は**半径3m**と大きく、干渉しやすいものでした。SPS2 で削除され、SPS3 にもありません。その削除も干渉低減に効いています。

具体的な内訳（Sender / Receiver の別や、それぞれが有効になる条件）は [SPS1 の詳細](/details/sps1/)・[SPS2 の詳細](/details/sps2/)・[SPS3 の詳細](/details/sps3/) を参照してください。
