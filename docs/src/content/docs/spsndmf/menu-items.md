---
title: メニュー項目を個別に配置する
sidebar:
  order: 6.5
---

SPS のメニュー項目は、通常は 1 つのフォルダにまとめて入ります。よく使う項目だけを別の場所に置きたいときは、項目ごとに配置用のコンポーネントを付けます。置き場所の決め方は Modular Avatar の MA Menu Item と同じです。

SPS3（1.1551.0 以降）で加わった機能です。SPS2 までは、項目を 1 つずつ別の場所に置くことはできませんでした。

配置用のコンポーネントは 2 種類あります。

| コンポーネント | 置ける項目 |
|---|---|
| SPS Socket Menu Item | Socket の ON / OFF の切り替え |
| SPS Mode Menu Item | Auto、Legacy Mode |

個別に置いた項目は、SPS のフォルダ（[SPS Menus](/spsndmf/sps-menus/) や [SPS Options](/spsndmf/sps-options/) の Path Override で決めた場所）からは外れます。すべての項目を個別に置いた場合、SPS のフォルダは作られません。

## Socket の切り替えを置く

1. 置きたい Socket が付いているオブジェクトを選びます。
2. インスペクタの **Add Component** から **SPS Socket Menu Item** を追加します。
3. 同じオブジェクトに **MA Menu Installer** を追加します（SPS Socket Menu Item のインスペクタにある **Add MA Menu Installer** ボタンでも追加できます）。
4. MA Menu Installer の「メニューを選択」で、項目を入れたいメニューを選びます。何も選ばなければ、メニューの一番上の階層に入ります。

項目の名前とアイコンは、[Socket](/spsndmf/socket/) の **Name in menu** と **Menu Icon** で決まります。

## Auto / Legacy Mode を置く

1. 空のオブジェクトをアバターの中に作り、**Add Component** から **SPS Mode Menu Item** を追加します。
2. **Toggle** で、置きたい項目（Auto または Legacy Mode）を選びます。
3. MA Menu Item と同じ方法で置き場所を決めます。MA Menu Item で作ったメニューの子にするか、MA Menu Installer を追加して入れたいメニューを選びます。両方を同時にすると項目が二重になるので、MA Menu Item の子にした場合は MA Menu Installer を付けないでください（インスペクタに警告が出ます）。

| 項目 | 説明 |
|---|---|
| Toggle | 置く項目です。Auto または Legacy Mode を選びます。 |
| Name | 項目の名前です。空のときは標準の名前になります。 |
| Icon | 項目のアイコンです。空のときはアイコンなしになります。 |

Auto と Legacy Mode は、同じ項目を複数の場所に置けます。Socket の切り替えは、1 つの Socket につき 1 か所です。

## 置いた結果を確認する

配置用のコンポーネントは、Modular Avatar のメニューのプレビューにも表示されます。ビルドする前に、項目がどこに入るかを確認できます。

## 項目が置かれない場合

配置用のコンポーネントは、その項目がアバターに作られる場合にだけ項目を置きます。次の場合は何も置かれません。

- **Socket の切り替え**
  - Socket の **Enable Menu Toggle** がオフになっている。
  - SPS Socket Menu Item を付けたオブジェクトに Socket がない（ビルド時に警告が出ます）。
- **Auto**
  - [SPS Options](/spsndmf/sps-options/) の **Include Auto Mode in Avatar** がオフになっている。
  - Auto の対象になる Socket（Enable Menu Toggle と Include in Auto selection? が両方オンのもの）が 1 つもない。
- **Legacy Mode** — 項目が作られるのは次のどちらかのときで、それ以外では置かれません。
  - SPS Options の **DPS/TPS/SPS1/SPS2 Plugs** がオン（既定）で、アバターに Socket がある。
  - SPS Options の **DPS/TPS/SPS1/SPS2 Sockets** と **DPS Socket Animations** が両方オンで、アバターに Plug か Socket がある。

## 同じ名前のオブジェクトにある Socket

同じ親の下に同じ名前のオブジェクトが複数あり、それぞれに Socket が付いている場合、その Socket の切り替えは個別に置けません（ビルド時にエラーになります）。どちらかのオブジェクトの名前を変えるか、Socket の **Use a global parameter** で別々の名前を付けてください。
