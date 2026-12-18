---
title: SPS Menus
sidebar:
  order: 6
---

SPS Menus は、SPS のメニュー（Socket の切り替えなど）をアバターのメニューのどこに入れるかを指定するための、オプションのコンポーネントです。付けなくても SPS は動作します（メニューに出す項目があれば、メニューの一番上の階層に「SPS」フォルダが追加されます）。

Modular Avatar の MA Menu Item と同じ感覚で使えます。**メニュー内の位置はこのオブジェクトを置いた場所**、**サブメニューの名前はこのオブジェクトの名前**で決まります。

SPS Menus が決めるのは置き場所だけです。メニューの設定やフォルダのアイコンは [SPS Options](/spsndmf/sps-options/) で指定します。

## 追加方法

Hierarchy でアバター（またはアバター内の適当なオブジェクト）を右クリックし、**SPSNDMF > Create SPS Menus** を選びます。アバター直下に「SPS」オブジェクト（SPS Menus + MA Menu Installer 付き）が作られ、そのままビルドするとメニューの一番上の階層に「SPS」フォルダが入ります。SPS Menus はアバターに 1 つだけ持てます。

## 既存のメニューの中に入れる

たとえば MA Menu Item で作った「身体」メニューの中に SPS メニューを入れたい場合:

1. 作成された「SPS」オブジェクトを、「身体」の MA Menu Item オブジェクトの子に移動します。
2. 「SPS」オブジェクトから **MA Menu Installer コンポーネントを削除**します（付けたままだとメニューが二重に表示されることがあります。インスペクタに警告が出ます）。

これだけで、ビルド後のメニューが「身体 > SPS」になります。

## 設定項目

### Create Parent Menu

ON（既定）のときは、このオブジェクトの名前のサブメニュー（フォルダ）を作ってその中に SPS メニューを入れます。OFF にすると、フォルダを作らず SPS メニューの中身をこの位置に直接並べます（MA Menu Group のような動作）。SPS2 と同じ設定です。

## SPS Options の Path Override との関係

[SPS Options](/spsndmf/sps-options/) の Path Override に場所が入っている場合は、そちらが優先され、SPS Menus は使われません（ビルド時に警告が出ます）。SPS Menus で場所を決めるときは、Path Override を空にしてください。

## 一部の項目だけ別の場所に置く

Socket の切り替えや Auto など、項目を 1 つずつ別の場所に置くこともできます。[メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。個別に置いた項目は、SPS Menus が置くメニューからは外れます。

## SPS2 の SPS Menus にあった設定

SPS2（1.1442.x まで）の SPS Menus には、置き場所のほかに次の 3 つの設定がありました。SPS3 では [SPS Options](/spsndmf/sps-options/) に移りました。SPS Menus に設定していた内容は引き継がれないため、使っていた場合は SPS Options を追加して設定し直してください。

| SPS2 の SPS Menus | SPS3 の SPS Options | 違い |
|---|---|---|
| Menu Icon（サブメニューのアイコン。Create Parent Menu が ON のときに使われ、未設定なら標準の SPS アイコン） | Icon Override | 働きは同じ |
| Save Sockets Between Worlds（ON にすると、Socket の ON / OFF がワールドを移動しても保持される） | Save Active Sockets Between Worlds | SPS2 では Auto Mode・Stealth Mode・Legacy Compatibility の状態も一緒に保存していました。SPS3 が保存するのは Socket の ON / OFF だけで、Auto と Legacy Mode は SPS Options のそれぞれの **Save Setting Between Worlds** で保存します |
| Legacy Mode enabled on avatar load（アバターを読み込んだ時点で、メニューの Legacy Compatibility を有効にしておくか。既定で ON） | Legacy Compatibility の Default On | 働きは同じ。メニューの項目名は Legacy Compatibility から Legacy Mode に変わりました |

SPS2 のゲーム内メニューにあった項目のうち、なくなったものは [SPS2 から SPS3 へ上げるとき](/spsndmf/upgrade-sps3/#メニュー) を参照してください。

## VRCFury からの移行

VRCFury で「SPS Options」を設定していた場合の扱いは、世代で違います。

- **SPS3**: [SPSNDMF Migrator](/migrator/overview/) で、そのまま SPSNDMF の SPS Options に変換できます。メニューの場所（Path Override）も引き継がれます。
- **SPS2**: SPS for NDMF に SPS Options が無かったので、Migrator は SPS Menus に変換していました。VRCFury 側でメニューの場所（例: `身体/SPS`）を指定していた場合、場所の指定は自動では引き継げないため、変換後に上の手順でオブジェクトを配置する必要がありました。

SPS2 で SPS Options を SPS Menus に変換しないままビルドした場合（VRCFury Stub の SPS Options をそのまま使う場合など）は、SPS Options の **SPS Menu Path Override** がメニューの場所になっていました。Path Override で指定したフォルダが、アバターに既にあるフォルダの中には入らない点は、SPS3 でも同じです（[SPS Options](/spsndmf/sps-options/#sps-menu)）。
