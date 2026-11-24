---
title: SPS Options
sidebar:
  order: 5.5
---

SPS Options は、アバター全体に関わる SPS の設定をまとめた、オプションのコンポーネントです。付けなくても SPS は動作し、その場合はすべて既定の設定になります。

## 追加方法

Hierarchy でアバター（またはアバター内の適当なオブジェクト）を右クリックし、**SPSNDMF > Create SPS Options** を選びます。アバターのルートに SPS Options が追加されます。SPS Options はアバターに 1 つだけ置いてください。

## SPS Menu

SPS のメニュー（Socket の切り替えなど）に関する設定です。

| 項目 | 説明 |
|---|---|
| Path Override | SPS のメニューを入れるフォルダの場所です。空のときは、メニューの一番上の階層に「SPS」フォルダが作られます。 |
| Icon Override | SPS のメニューを入れるフォルダのアイコンです。未設定のときは標準の SPS アイコンになります。 |
| Save Active Sockets Between Worlds | オンにすると、Socket の ON / OFF がワールドを移動しても保持されます。 |

:::note
Path Override で指定したフォルダは、メニューの一番上の階層から新しく作られます。Modular Avatar などで作った既存のメニューに同じ名前のフォルダがあっても、その中には入りません。

既存のメニューの中に入れたいときは、Path Override を空にして [SPS Menus](/spsndmf/sps-menus/) を使ってください。項目を 1 つずつ別の場所に置きたいときは [メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。
:::

## Legacy Compatibility

DPS / TPS / SPS1 / SPS2 といった以前の方式との互換性の設定です。

| 項目 | 説明 |
|---|---|
| DPS/TPS/SPS1/SPS2 Plugs | 自分の Socket を、ほかの人の以前の方式の Plug に対応させます。Socket 1 つにつきライトが 2 つ増えます。 |
| DPS/TPS/SPS1/SPS2 Sockets | 自分の Plug を、ほかの人の以前の方式の Socket に対応させます。Plug 1 つにつき Contact Sender が 2 つ増えます。 |
| TPS Plug Animations | 通常は使いません。Socket 1 つにつき Contact Sender が 1 つ増えます。 |
| DPS Socket Animations | 通常は使いません。Plug 1 つにつきライトが 1 つ増えます。 |

「DPS/TPS/SPS1/SPS2 Sockets」以外の 3 つは、メニューの **Legacy Support** がオンの間だけ働きます。Legacy Support がオンの間は、同時に有効にできる Socket は 1 つだけです。

Legacy Support の項目がメニューに作られる場合は、次の設定が表示されます。

| 項目 | 説明 |
|---|---|
| Default On | アバターを読み込んだ時点で Legacy Support をオンにしておくかどうかです。 |
| Save Setting Between Worlds | オンにすると、Legacy Support の ON / OFF がワールドを移動しても保持されます。 |

## Auto Mode

Auto は、Plug が触れた Socket を自動で有効にする機能です。

| 項目 | 説明 |
|---|---|
| Include Auto Mode in Avatar | オフにすると、Auto の機能とメニュー項目をアバターに含めません。 |
| Default On | アバターを読み込んだ時点で Auto をオンにしておくかどうかです。 |
| Save Setting Between Worlds | オンにすると、Auto の ON / OFF がワールドを移動しても保持されます。 |
