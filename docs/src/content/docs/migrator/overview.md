---
title: SPSNDMF Migrator
sidebar:
  order: 1
---

SPSNDMF Migrator（`net.nrzk.spsndmf-migrator`）は、SPS 関連コンポーネントの相互変換を行うエディタ拡張です。

## 役割

VRCFury / VRCFury Stub / SPSNDMF / Modular Avatar / VRChat Contacts の間で、SPS 関連コンポーネントを相互変換するエディタ拡張です。VRCFury 本体は必須ではなく、[VRCFury Stub](/vfstub/overview/) が入っている環境でも動作します。

:::caution
VRCFury Stub は VRCFury 本体と同時にインストールすることはできません。VRCFuryをアンインストールしてから導入してください。
:::

## 使い方

1. Unity メニューから `Tools/SPSNDMF/Migrator` を開きます。
2. Hierarchy で変換対象の GameObject（通常はアバタールート）を選択します。
3. 変換方向を選びます（`VRCFury → SPSNDMF` または `SPSNDMF → VRCFury`）。※対応する方向はコンポーネントの種類によって異なります（下の「変換対象」表を参照）。
4. `VRCFury → SPSNDMF` のときは、必要に応じて追加の変換チェックボックスを選択します（既定はすべてON）。
   - **VRCFury Global Collider を MA Global Collider に変換**
   - **VRCFury Haptic Touch Receiver を VRC Contact Receiver に変換**
   - **VRCFury Haptic Touch Sender を VRC Contact Sender に変換**
   
   いずれも Plug/Socket 以外の関連コンポーネントを、対応する変換先へ含めるかどうかのチェックボックスです（詳しくは下の「変換対象」表を参照）。
5. `プレビュー` で変換予定の内容を確認し、`実行` で適用します。適用後は Ctrl+Z で取り消し可能です。

## 変換対象

| 変換元 | 変換先 | 方向 |
|---|---|---|
| VRCFury Plug/Socket | SPSNDMF Plug/Socket | 双方向 |
| VRCFury SPS Options | SPSNDMF SPS Options | 双方向 |
| SPSNDMF SPS Menus | VRCFury SPS Options の Path Override | SPSNDMF → VRCFury のみ |
| VRCFury Global Collider | MA Global Collider | VRCFury → NDMF のみ |
| VRCFury Haptic Touch Receiver | VRC Contact Receiver × 2（子オブジェクト） | VRCFury → VRChat ネイティブコンポーネント のみ |
| VRCFury Haptic Touch Sender | VRC Contact Sender | VRCFury → VRChat ネイティブコンポーネント のみ |

この表は SPS3（SPS for NDMF 1.1551.0 以降）での対応です。SPS3 では SPS for NDMF にも SPS Options があるので、SPS Options は、メニューの場所（Path Override）を含めてそのまま変換されます。

SPS2（SPS for NDMF 1.1442.x まで）には SPS Options が無く、VRCFury の SPS Options は SPSNDMF の SPS Menus と双方向に変換していました。その場合、フォルダの名前は引き継がれますが、どのフォルダの中に置くかは引き継がれないので、手動で設定し直す必要がありました。

SPSNDMF のメニュー配置用コンポーネントには、VRCFury 側に対応するものがありません。VRCFury でメニューの場所を決められるのは、SPS Options の Path Override（フォルダの名前）だけだからです。`SPSNDMF → VRCFury` では次のように扱われます。

- [SPS Menus](/spsndmf/sps-menus/) は、オブジェクトの名前が SPS Options の Path Override に入り、SPS Menus 自体は取り除かれます。
  - メニューの中のどこに置いていたかは引き継がれません。Modular Avatar のメニューの中に置いていた場合は、変換結果に警告が出るので、Path Override を確認してください。
  - SPS Options の Path Override がすでに入っているときは、何も入りません。SPS for NDMF でも Path Override が優先され、SPS Menus は使われていなかったためです。
  - Create Parent Menu をオフにしていた（フォルダを作らずに並べていた）場合は、VRCFury で同じ並べ方ができないため Path Override には入らず、項目は「SPS」フォルダに入ります。
  - SPS Menus が複数あるときは、最初の 1 つだけが変換されます。
- [SPS Socket Menu Item / SPS Mode Menu Item](/spsndmf/menu-items/) は変換されず、そのまま残ります。

Global Collider と Haptic Touch Receiver / Sender の3種類は VRCFury → NDMF 方向のみに対応しており、逆方向（NDMF → VRCFury）の変換はできません。既存の VRCFury アバターをこれらのコンポーネントごと移行する場合の全体的な流れは [移行の流れ](/migrator/migration-flow/) を参照してください。
