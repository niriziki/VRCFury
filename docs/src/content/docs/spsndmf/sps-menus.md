---
title: SPS Menus
sidebar:
  order: 6
---

SPS Menus は、SPS のメニュー（Socket の切り替えなど）をアバターのメニューのどこに入れるかを指定するための、オプションのコンポーネントです。付けなくても SPS は動作します（メニューの一番上の階層に「SPS」フォルダが追加されます）。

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

ON（既定）のときは、このオブジェクトの名前のサブメニュー（フォルダ）を作ってその中に SPS メニューを入れます。OFF にすると、フォルダを作らず SPS メニューの中身をこの位置に直接並べます（MA Menu Group のような動作）。

## SPS Options の Path Override との関係

[SPS Options](/spsndmf/sps-options/) の Path Override に場所が入っている場合は、そちらが優先され、SPS Menus は使われません（ビルド時に警告が出ます）。SPS Menus で場所を決めるときは、Path Override を空にしてください。

## 一部の項目だけ別の場所に置く

Socket の切り替えや Auto など、項目を 1 つずつ別の場所に置くこともできます。[メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。個別に置いた項目は、SPS Menus が置くメニューからは外れます。

## 以前の SPS Menus にあった設定

以前の SPS Menus には Menu Icon、Save Sockets Between Worlds、Legacy Mode enabled on avatar load という設定がありましたが、これらは [SPS Options](/spsndmf/sps-options/) に一本化されました。SPS Menus に設定していた内容は引き継がれないため、使っていた場合は SPS Options を追加して設定し直してください。

| 以前の SPS Menus | SPS Options |
|---|---|
| Menu Icon | Icon Override |
| Save Sockets Between Worlds | Save Active Sockets Between Worlds |
| Legacy Mode enabled on avatar load | Legacy Compatibility の Default On |

## VRCFury からの移行

VRCFury で「SPS Options」を設定していた場合は、[SPSNDMF Migrator](/migrator/overview/) でそのまま SPSNDMF の SPS Options に変換できます。メニューの場所（Path Override）も引き継がれます。
