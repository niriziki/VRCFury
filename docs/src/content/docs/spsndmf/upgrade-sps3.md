---
title: SPS2 から SPS3 へ上げるとき
sidebar:
  order: 3.5
---

SPS for NDMF を 1.1442.x（SPS2）から 1.1551.0 以降（SPS3）に上げるときに、既存のアバターで変わる点をまとめます。世代ごとのしくみの違いは [SPS1・SPS2・SPS3](/spsndmf/versions/) を参照してください。

変わる理由は 2 つです。Socket の位置の伝え方が共有テクスチャから VRChat の Contacts に変わったことと、Plug / Socket ごとにあった「以前の方式との互換」の設定が、アバター全体で 1 つの [SPS Options](/spsndmf/sps-options/) にまとまったことです。

## 必要なもの

SPS3 には **VRChat SDK 3.10.6 以降**が必要です（SPS2 は 3.7.6 以降）。VCC / ALCOM で SPS for NDMF を更新する前に、プロジェクトの VRChat SDK（Avatars）を 3.10.6 以降にしてください。

## 自動で引き継がれるもの

Plug / Socket の設定は、自動で新しい形式へ変換されます。絞り込みは、タグからチャンネル（**Channels**）に変わります。

| SPS2 | SPS3 |
|---|---|
| Plug の Include Tags、Socket の Tags | カスタムチャンネル |
| Plug の Include 'Global' SPS2 Tag、Socket の 'Global' SPS2 Tag | Include Public SPS Channel |
| Plug の Exclude sockets on own Hips | Exclude own hip sockets if plug is on hips |

変換後は、インスペクターの **Final channel list** で、反応するチャンネルを確認してください。

SPS2 で 'Global' SPS2 Tag をオフにし、タグも付けていなかった Plug / Socket は、変換後にチャンネルが 1 つも無くなり、ビルドがエラーになります。カスタムチャンネルを追加するか、Include Public SPS Channel をオンにしてください。

Guided Path の中継地点と、区間ごとの収束の設定も引き継がれます。

:::caution[プレハブの Plug / Socket をシーン上で編集できるようにしている場合]
**Allow Editing on Prefab Instances** をオンにしている場合（[プレハブの中の Socket / Plug を編集する](/spsndmf/prefab-instances/)）、プレハブに付いている Plug / Socket は自動では変換されません。更新したあとに **Tools > SPSNDMF > SPS > Migrate Project Data** を実行してください。

実行するまで、これらの Plug / Socket は灰色になり、編集できません。インスペクターには変換後の内容が表示されます。ビルドは実行前でもでき、インスペクターに表示される変換後の内容で動きます。

Allow Editing on Prefab Instances がオフ（既定）の場合は、何もしなくてかまいません。
:::

## 効かなくなる設定

次の設定は、値が残っていても SPS3 では使われません。インスペクターにも表示されなくなります。

| SPS2 の設定 | SPS3 での扱い |
|---|---|
| Plug の Exclude Tags | 使われません。チャンネルには、除外の指定がありません。Exclude Tags で避けていた Socket にも、公開チャンネルで向かうようになります。避けたいときは、その Socket の Include Public SPS Channel をオフにして、カスタムチャンネルで相手を決めてください |
| Plug の **Include 'Global' SPS1/DPS/TPS Tag** | [SPS Options](/spsndmf/sps-options/) の **DPS/TPS/SPS1/SPS2 Sockets** に移りました（アバター全体で 1 つ） |
| Plug の **Add legacy DPS tip light** | SPS Options の **DPS Socket Animations** に移りました（アバター全体で 1 つ）。ゲーム内のメニューの DPS Tip Light はなくなり、Legacy Mode がオンの間に働きます |
| Plug の **Auto-configure Poiyomi TPS** | 設定がなくなりました |
| Plug の **Allow Hole Overrun** | 設定がなくなりました |
| Socket の **Enable Legacy Compatibility** | SPS Options の **DPS/TPS/SPS1/SPS2 Plugs** に移りました（アバター全体で 1 つ） |
| Socket の **Enable hand touch zone?** | 設定がなくなりました。手で触れたことを触覚アプリへ伝える範囲は、腰にある Hole の Socket に自動で付きます（SPS2 の Auto と同じ考え方です）。それ以外の Socket に付ける（On）、付けない（Off）、奥行きを指定する、はできなくなりました |
| Guided Path の接線（Customize Tangent）の調整 | 設定がなくなり、値は使われません。中継地点の上限は、3 つから 4 つに増えました |
| Socket の Override Legacy Type の One-Way Ring | Ring として扱われます |
| アクションの **Change SPS Tags** | **Legacy Change SPS Tags** という名前になり、効果はありません。代わりに **Change SPS Channels** を使います |

SPS Options に移った設定は、Plug / Socket ごとの値は引き継がれず、既定の設定に戻ります。SPS2 で既定から変えていた場合は、SPS Options を追加して設定し直してください。

- Socket の Enable Legacy Compatibility をオフにしてライトを減らしていた場合、SPS3 では既定でライトが付きます。SPS Options の **DPS/TPS/SPS1/SPS2 Plugs** をオフにしてください。
- Plug の Include 'Global' SPS1/DPS/TPS Tag をオフにしていた場合、SPS3 では既定で以前の方式の Socket にも向かい、Plug 1 つにつき Contact Sender が 2 つ増えます。SPS Options の **DPS/TPS/SPS1/SPS2 Sockets** をオフにしてください。
- Plug の Add legacy DPS tip light をオンにしていた場合、SPS3 では既定でオフです。SPS Options の **DPS Socket Animations** をオンにしてください。

SPS2 では Socket ごと・Plug ごとに設定していました（Add legacy DPS tip light は、1 つの Plug でオンにするとすべての Plug に付きました）。SPS3 ではアバター全体で 1 つの設定です。

## メニュー

SPS3 では、ゲーム内の SPS メニューが次のように変わります。

| | SPS2 | SPS3 |
|---|---|---|
| 項目の並び | Socket の切り替えは「SPS」フォルダ、設定の項目はその中の「Options」フォルダ | すべて「SPS」フォルダの中に並ぶ（Options フォルダはない） |
| Auto | **Auto Mode**。Auto の対象になる Socket が 2 つ以上あるときに作られる | **Auto**。対象になる Socket が 1 つでもあれば作られる（SPS Options でアバターに含めないこともできる） |
| 以前の方式向けの点光源の切り替え | **Legacy Compatibility**。Enable Legacy Compatibility がオンでメニュートグルを持つ Socket があるときに作られる | **Legacy Mode**。SPS Options の DPS/TPS/SPS1/SPS2 Plugs がオン（既定）で、Socket があれば作られる |
| 上の項目がオンの間、1 つずつしか ON にできない Socket | Enable Legacy Compatibility をオンにした Socket だけ | メニューにあるすべての Socket |
| Stealth Mode（触覚は自分だけに働き、他の人からは見えなくなる） | ある | なくなりました |
| DPS Tip Light | Add legacy DPS tip light を使う Plug があるときに作られる | なくなりました（Legacy Mode がオンの間に働く） |
| Disable Depth Pass・Disable Realtime Shadows | 変形がオンの Plug があるときに作られる | なくなりました |

Legacy Compatibility と Legacy Mode は、どちらも既定でオンです。

SPS2 で SPS Menus に設定していた Menu Icon・Save Sockets Between Worlds・Legacy Mode enabled on avatar load は、SPS Options に移り、値は引き継がれません。設定し直してください（[SPS Menus](/spsndmf/sps-menus/#sps2-の-sps-menus-にあった設定)）。

保存される範囲も変わりました。SPS2 の Save Sockets Between Worlds は、Socket の ON / OFF に加えて、Auto Mode・Stealth Mode・Legacy Compatibility の状態も保存していました。SPS3 の **Save Active Sockets Between Worlds** が保存するのは Socket の ON / OFF だけです。Auto と Legacy Mode の状態を保存したいときは、SPS Options のそれぞれの **Save Setting Between Worlds**（既定でオフ）をオンにしてください。

SPS3 では、メニュー項目を 1 つずつ別の場所に置けるようになりました。[メニュー項目を個別に配置する](/spsndmf/menu-items/) を参照してください。

## 保存されたメニューの値と OSC のアドレス

Socket の切り替え・Auto・Legacy Mode のパラメーター名は、SPS3 で付け方が変わりました。そのため、上げた直後は次のようになります。

- **Save Sockets Between Worlds** などで保存されていた ON / OFF の値は引き継がれません。
- OSC で SPS のパラメーターを読み書きしているツールは、新しい名前に設定し直す必要があります。

SPS3 のパラメーター名は、次のものから決まります。ビルドし直しても名前は変わりません。

| 項目 | 名前を決めるもの |
|---|---|
| Socket の切り替え | アバターの Blueprint ID と、Socket のオブジェクトの場所（パス）。Socket のオブジェクトの名前や置き場所を変えると変わります |
| Auto・Legacy Mode | アバターの Blueprint ID |

Socket の切り替えの名前を固定したいときは、Socket の **Use a global parameter** で自分で名前を決められます（[Socket](/spsndmf/socket/#メニュートグル)）。

触覚アプリ向けのパラメーター名も変わりました（`OGB/Pen/…` → `OGB/Plug/…`、`OGB/Orf/…` → `OGB/Socket/…`。[OGB Haptics](/spsndmf/ogb-haptics/)）。

## 以前の方式の相手との反応

SPS3 に上げたあなたのアバターと、SPS2 のままの人のアバターとの反応は、次のようになります。SPS3 から見ると、SPS2 は SPS1・DPS・TPS と同じ「以前の方式」です。

| 組み合わせ | 反応する条件 |
|---|---|
| SPS2 の人の Plug が、あなたの SPS3 の Socket に向かう | あなたの SPS Options の **DPS/TPS/SPS1/SPS2 Plugs** がオンで、ゲーム内の **Legacy Mode** がオン（どちらも既定でオン）。相手の Plug では Include 'Global' SPS1/DPS/TPS Tag がオン（既定でオン） |
| あなたの SPS3 の Plug が、SPS2 の人の Socket に向かう | あなたの SPS Options の **DPS/TPS/SPS1/SPS2 Sockets** がオン（既定でオン）。Legacy Mode には関係しません |

SPS2 同士のときと比べて、次の制約があります。

- SPS2 の人の Plug は、あなたの Socket が出す点光源を目印にします。そのため Legacy Mode をオンにしておく必要があり、その間は Socket を 1 つずつしか ON にできません。
- Guided Path は伝わりません。どちらの向きでも、Plug は Socket の入口に向かって曲がるだけです。中継地点の位置を、SPS2 は共有テクスチャで、SPS3 は Contacts で伝えるためです。
- 反応するのは、公開チャンネル（**Include Public SPS Channel**）がオンの Plug / Socket だけです。自分で追加したチャンネルは、SPS2 の相手には伝わりません。

詳しくは [以前の方式との互換](/spsndmf/versions/#以前の方式との互換) を参照してください。

## パフォーマンスランク

SPS3 は SPS2 と比べて、Socket・Plug ごとの Mesh Renderer とマテリアルスロットが無くなる一方、パフォーマンスランクに数えられる Contacts が増えます（Plug 1 つにつき 4 個から 10 個へ）。数は [リソース消費とパフォーマンスランク](/spsndmf/versions/#リソース消費とパフォーマンスランク) を参照してください。
