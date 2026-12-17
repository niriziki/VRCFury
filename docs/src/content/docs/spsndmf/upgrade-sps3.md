---
title: SPS2 から SPS3 へ上げるとき
sidebar:
  order: 3.5
---

SPS for NDMF を 1.1442.x（SPS2）から 1.1551.0 以降（SPS3）に上げるときに、既存のアバターで変わる点をまとめます。世代ごとのしくみの違いは [SPS1・SPS2・SPS3](/spsndmf/versions/) を参照してください。

## 必要なもの

SPS3 には **VRChat SDK 3.10.6 以降**が必要です。VCC / ALCOM で SPS for NDMF を更新する前に、プロジェクトの VRChat SDK（Avatars）を 3.10.6 以降にしてください。

## 自動で引き継がれるもの

Plug / Socket の設定は、自動で新しい形式へ変換されます。

- **タグ → チャンネル**: SPS2 のタグ（Plug の Include Tags、Socket の Tags）は、チャンネル（**Channels**）のカスタムチャンネルに移ります。「'Global' SPS2 Tag」は **Include Public SPS Channel** に、Plug の「Exclude sockets on own Hips」は **Exclude own hip sockets if plug is on hips** に移ります。変換後は、インスペクターの **Final channel list** で、反応するチャンネルを確認してください。

:::caution
アバターや衣装のプレハブに付いている Plug / Socket で、シーン上で設定を変えている場合は注意が必要です。[プレハブの中の Socket / Plug を編集する](/spsndmf/prefab-instances/) を参照してください。
:::

## 効かなくなる設定

次の設定は、値が残っていても SPS3 では使われません。インスペクターにも表示されなくなります。

| SPS2 の設定 | SPS3 での扱い |
|---|---|
| Plug の Exclude Tags | 使われません。チャンネルに移りません |
| Plug の「Include 'Global' SPS1/DPS/TPS Tag」 | [SPS Options](/spsndmf/sps-options/) の **DPS/TPS/SPS1/SPS2 Sockets** に移りました（アバター全体で 1 つ） |
| Plug の「Add legacy DPS tip light」 | SPS Options の **DPS Socket Animations** に移りました |
| Plug の **Allow Hole Overrun** | 設定がなくなりました |
| Socket の **Enable Legacy Compatibility** | SPS Options の **DPS/TPS/SPS1/SPS2 Plugs** に移りました（アバター全体で 1 つ） |
| Socket の **Enable hand touch zone?** | 設定がなくなり、手で触れたときの範囲は作られません |
| Guided Path の接線（Tangent）の調整 | 使われません。中継地点は 4 つまでで、5 つ目以降は使われません |
| Socket の Override Legacy Type の One-Way Ring | Ring として扱われます |
| アクションの **Change SPS Tags** | **Legacy Change SPS Tags** という名前になり、効果はありません。代わりに **Change SPS Channels** を使います |

SPS Options に移った設定は、Plug / Socket ごとの値は引き継がれません。SPS2 で Socket の Enable Legacy Compatibility をオフにしてライトを減らしていた場合、SPS3 では既定でライトが付きます。減らしたいときは、SPS Options を追加して **DPS/TPS/SPS1/SPS2 Plugs** をオフにしてください。

## メニュー

SPS3 では、ゲーム内の SPS メニューが次のように変わります。

| SPS2 | SPS3 |
|---|---|
| Socket の切り替えは「SPS」フォルダ、Auto Mode・Stealth Mode・Legacy Compatibility はその中の「Options」フォルダ | Socket の切り替え・**Auto**・**Legacy Mode** は、すべて「SPS」フォルダの中に並ぶ |
| Stealth Mode がある | Stealth Mode はなくなりました |
| Auto Mode は、Auto の対象になる Socket が 2 つ以上あるときに作られる | Auto は、対象になる Socket が 1 つでもあれば作られる（SPS Options でアバターに含めないこともできる） |
| Legacy Compatibility がオンの間、1 つずつしか ON にできないのは Enable Legacy Compatibility をオンにした Socket だけ | Legacy Mode がオンの間は、メニューにあるすべての Socket が 1 つずつしか ON にできない |

SPS2 で SPS Menus に設定していた Menu Icon・Save Sockets Between Worlds・Legacy Mode enabled on avatar load は、SPS Options に移り、値は引き継がれません。設定し直してください（[SPS Menus](/spsndmf/sps-menus/#以前の-sps-menus-にあった設定)）。

Save Active Sockets Between Worlds は Socket の ON / OFF だけを保存します。Auto と Legacy Mode の状態を保存したいときは、SPS Options のそれぞれの **Save Setting Between Worlds** をオンにしてください。

メニュー項目を 1 つずつ別の場所に置く方法は [メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。

## 保存されたメニューの値と OSC のアドレス

Socket の切り替え・Auto・Legacy Mode のパラメーター名は、SPS3 で付け方が変わりました。そのため、上げた直後は次のようになります。

- **Save Active Sockets Between Worlds** などで保存されていた ON / OFF の値は引き継がれません。
- OSC で SPS のパラメーターを読み書きしているツールは、新しい名前に設定し直す必要があります。

SPS3 のパラメーター名は、アバターの Blueprint ID と、Socket のオブジェクトの場所（パス）から決まります。ビルドし直しても名前は変わりませんが、Socket のオブジェクトの名前や置き場所を変えると変わります。名前を固定したいときは、Socket の **Use a global parameter** で自分で名前を決められます（[Socket](/spsndmf/socket/#メニュートグル)）。

## 以前の方式の相手との反応

SPS2 の人の Plug は、あなたの SPS3 の Socket の点光源を目印に曲がります（その Plug で SPS1/DPS/TPS への対応が有効な場合。既定で有効です）。そのため、**DPS/TPS/SPS1/SPS2 Plugs** がオンで、あなたが Legacy Mode をオンにしている必要があります。あなたの SPS3 の Plug は、**DPS/TPS/SPS1/SPS2 Sockets** がオンなら SPS2 の Socket に向かいます。詳しくは [以前の方式との互換](/spsndmf/versions/#以前の方式との互換) を参照してください。

## パフォーマンスランク

SPS3 は SPS2 と比べて、Socket・Plug ごとの Mesh Renderer とマテリアルスロットが無くなる一方、パフォーマンスランクに数えられる Contacts が増えます。数は [リソース消費とパフォーマンスランク](/spsndmf/versions/#リソース消費とパフォーマンスランク) を参照してください。
