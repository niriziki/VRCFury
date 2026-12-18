---
title: Contacts Play Mode Fixes
sidebar:
  order: 1
---

Contacts Play Mode Fixes（`net.nrzk.contacts-playmode-fixes`）は、Unity のプレイモードで VRChat の Contact が正しく働くようにするエディタ拡張です。

SPS3 の SPS for NDMF（1.1551.0 以降）を入れると一緒に入ります。自分で入れたり設定したりする必要はありません。SPS1・SPS2 の SPS for NDMF には付いてきません。

## 役割

SPS は、Contact を使って次の 2 つを調べて動きます。

- 触れてきた相手が、自分のアバターか他のアバターか
- 相手の大きさ・距離・速さ

VRChat の中ではどちらも正しく伝わります。Unity のプレイモードでは、VRChat SDK や動作確認用のツール（Gesture Manager・Av3Emulator）が VRChat と同じようには動かないため、正しく伝わらないことがあります。

Contacts Play Mode Fixes は、Unity エディタの中で次の点を補います。

| 対象 | 補う内容 |
|---|---|
| VRChat SDK | 自分と他のアバターを見分ける番号を、アバターごとに正しく振ります。 |
| Gesture Manager | 上の番号が書き換えられないようにします（PhysBone の番号も同じ扱いです）。 |
| Gesture Manager / Av3Emulator | 相手の大きさ・距離・速さなどの値を、アニメーターまで届けます。 |

次の場合は、その分の補正をしません。

- Gesture Manager や Av3Emulator を入れていないプロジェクト
- VRChat SDK・Gesture Manager・Av3Emulator が、同じ点をすでに自分で直している版

## 影響する範囲

- **Unity エディタの中だけ**で働きます。アップロードしたアバターの動作は変わりません。
- SPS を使っていないアバターの Contact にも働きます。VRChat SDK への補正はプレイモードで動くすべての Contact に、Gesture Manager・Av3Emulator への補正はそれぞれのツールが動かしている Contact に働きます。

## 補正をやめる

**Tools → Contacts Play Mode Fixes → Enabled** のチェックを外すと、すべての補正をやめます。もう一度チェックを入れると元に戻ります。切り替えると、スクリプトの再読み込みが走ります。

これは Unity エディタ（PC）全体の設定で、アバターやプロジェクトには保存されません。プレイモード中は切り替えられません。

:::note
補正が働いている環境でこれをやめると、自分と他のアバターの区別や、相手の大きさ・距離・速さがプレイモードで正しく伝わらなくなります。そのため、プレイモードで見た SPS の動きは VRChat の中での動きと一致しなくなります。アップロードしたアバターの動作は変わりません。
:::
