---
title: SPS Options
sidebar:
  order: 5.5
---

SPS Options は、アバター全体に関わる SPS の設定をまとめた、オプションのコンポーネントです。付けなくても SPS は動作し、その場合はすべて既定の設定になります。

SPS3（1.1551.0 以降）で加わったコンポーネントです。SPS2 では Plug・Socket ごとや SPS Menus にあった設定の一部が、ここに移りました。移った設定の値は引き継がれません（[SPS2 から SPS3 へ上げるとき](/spsndmf/upgrade-sps3/)）。それぞれの項目に、SPS2 でどこにあったかを書いています。

## 追加方法

Hierarchy でアバター（またはアバター内の適当なオブジェクト）を右クリックし、**SPSNDMF > Create SPS Options** を選びます。アバターのルートに SPS Options が追加されます。SPS Options はアバターに 1 つだけ置いてください。

## SPS Menu

SPS のメニュー（Socket の切り替えなど）に関する設定です。

| 項目 | 説明 | SPS2 では |
|---|---|---|
| Path Override | SPS のメニューを入れるフォルダの場所です。空のとき（既定）は、[SPS Menus](/spsndmf/sps-menus/) があればその場所に、無ければメニューの一番上の階層の「SPS」フォルダに入ります。 | VRCFury の SPS Options の SPS Menu Path Override |
| Icon Override | SPS のメニューを入れるフォルダのアイコンです。未設定のときは標準の SPS アイコンになります。SPS Menus の Create Parent Menu をオフにしているときは、フォルダが作られないので使われません。 | SPS Menus の Menu Icon |
| Save Active Sockets Between Worlds | オンにすると、Socket の ON / OFF がワールドを移動しても保持されます（既定でオフ）。Auto と Legacy Mode の状態は含みません。 | SPS Menus の Save Sockets Between Worlds。SPS2 では Auto Mode・Stealth Mode・Legacy Compatibility の状態も一緒に保存していました |

:::note
Path Override で指定したフォルダは、メニューの一番上の階層から新しく作られます。Modular Avatar などで作った既存のメニューに同じ名前のフォルダがあっても、その中には入りません。たとえば `身体/SPS` を指定すると、既存の「身体」とは別に、SPS だけが入った「身体」フォルダがもう 1 つできます。

既存のメニューの中に入れたいときは、Path Override を空にして [SPS Menus](/spsndmf/sps-menus/) を使ってください。項目を 1 つずつ別の場所に置きたいときは [メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。
:::

## Legacy Compatibility

以前の方式（DPS・TPS・SPS1・SPS2）のアバターと反応させるための設定です。SPS3 同士は、ここの設定に関係なく反応します。

| 項目 | 既定 | 説明 | SPS2 では |
|---|---|---|---|
| DPS/TPS/SPS1/SPS2 Plugs | オン | ほかの人の以前の方式の Plug が、自分の Socket に向かって曲がるようにします。以前の方式の Plug は点光源を目印にするので、Socket 1 つにつき点光源が 2 つ増えます。 | Socket ごとの Enable Legacy Compatibility（既定でオン） |
| DPS/TPS/SPS1/SPS2 Sockets | オン | 自分の Plug が、ほかの人の以前の方式の Socket に向かって曲がるようにします。Plug 1 つにつき Contact Sender が 2 つ増えます。 | Plug ごとの Include 'Global' SPS1/DPS/TPS Tag（既定でオン） |
| TPS Plug Animations (Not Recommended, Rare) | オフ | 相手の TPS の Plug に「Socket に近づくと動くアニメーション」が組まれている場合に、自分の Socket でもそれが動くようにします。Socket 1 つにつき Contact Sender が 1 つ増えます。**DPS/TPS/SPS1/SPS2 Plugs** がオンのときだけ選べます。 | 設定は無く、Socket が常にこの Contact Sender を出していました |
| DPS Socket Animations (Not Recommended, Rare) | オフ | 相手の DPS の Socket に「Plug の先端の点光源に反応するアニメーション」が組まれている場合に、自分の Plug でもそれが動くようにします。Plug 1 つにつき点光源が 1 つ増えます。**DPS/TPS/SPS1/SPS2 Sockets** がオンのときだけ選べます。 | Plug ごとの Add legacy DPS tip light（既定でオフ）。ゲーム内のメニューの DPS Tip Light で点けていました |

下の 2 つは、そうしたアニメーションを組んだ相手と合わせたいときだけオンにする設定です。Contact や点光源が増えるので、必要がなければオフのままにしてください。

### Legacy Mode

「DPS/TPS/SPS1/SPS2 Sockets」以外の 3 つは、ゲーム内のメニューの **Legacy Mode** がオンの間だけ働きます。Legacy Mode は、これらの点光源や Contact Sender を点けるか消すかを、ゲーム内で切り替える項目です。SPS2 のメニューの Legacy Compatibility にあたります。

Legacy Mode がオンの間は、Socket を 1 つ ON にすると他の Socket が OFF になります。点光源を目印にする以前の方式の Plug は、点光源を出している Socket が近くに複数あると、正しく見分けられないためです（[SPS1 / DPS 特有の制限](/spsndmf/versions/#sps1--dps-特有の制限-同時に扱える-socket-は実質1個まで)）。SPS2 で 1 つずつに絞られたのは Enable Legacy Compatibility がオンの Socket どうしだけでしたが、SPS3 ではメニューにあるすべての Socket が対象です。

Include Public SPS Channel をオフにした Socket / Plug には、以前の方式向けの点光源や Contact Sender は作られません。以前の方式の相手には、公開チャンネルしか伝わらないためです。

Legacy Mode の設定は、**DPS/TPS/SPS1/SPS2 Plugs** がオンのとき（または **DPS/TPS/SPS1/SPS2 Sockets** と **DPS Socket Animations** が両方オンのとき）にインスペクターに表示されます。メニューに項目が作られる条件は [メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。

| 項目 | 既定 | 説明 | SPS2 では |
|---|---|---|---|
| Default On | オン | アバターを読み込んだ時点で Legacy Mode をオンにしておくかどうかです。 | SPS Menus の Legacy Mode enabled on avatar load（既定でオン） |
| Save Setting Between Worlds | オフ | オンにすると、Legacy Mode の ON / OFF がワールドを移動しても保持されます。 | SPS Menus の Save Sockets Between Worlds で一緒に保存していました |

## Auto Mode

Auto は、Plug が触れた Socket を自動で有効にする機能です。

| 項目 | 既定 | 説明 | SPS2 では |
|---|---|---|---|
| Include Auto Mode in Avatar | オン | オフにすると、Auto の機能とメニュー項目をアバターに含めません。 | 設定は無く、Auto の対象になる Socket が 2 つ以上あると Auto Mode が作られていました。SPS3 では 1 つでもあれば作られます |
| Default On | オフ | アバターを読み込んだ時点で Auto をオンにしておくかどうかです。 | 設定は無く、オフで読み込まれていました（Save Sockets Between Worlds がオンなら前回の状態） |
| Save Setting Between Worlds | オフ | オンにすると、Auto の ON / OFF がワールドを移動しても保持されます。 | SPS Menus の Save Sockets Between Worlds で一緒に保存していました |
