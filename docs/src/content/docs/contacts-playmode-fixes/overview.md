---
title: Contacts Play Mode Fixes
sidebar:
  order: 1
---

Contacts Play Mode Fixes（`net.nrzk.contacts-playmode-fixes`）は、Unity のプレイモードで VRChat の Contact が正しく働くようにするエディタ拡張です。

SPS for NDMF を入れると一緒に入ります。自分で入れたり設定したりする必要はありません。

## 役割

SPS は、Contact を使って「触れてきた相手が自分か他のアバターか」「相手の大きさ・距離・速さ」を調べて動きます。VRChat 上では問題なく働きますが、Unity のプレイモードでは、VRChat SDK や動作確認用のツールの都合で、この 2 つが正しく伝わらないことがあります。

Contacts Play Mode Fixes は、Unity エディタの中で次の点を補います。

| 対象 | 補う内容 |
|---|---|
| VRChat SDK | 自分と他のアバターを見分ける番号を、アバターごとに正しく振ります。 |
| Gesture Manager | 上の番号が書き換えられないようにします（PhysBone の番号も同じ扱いです）。 |
| Gesture Manager / Av3Emulator | 相手の大きさ・距離・速さなどの値を、アニメーターまで届けます。 |

Gesture Manager や Av3Emulator を入れていないプロジェクトでは、その分は何もしません。VRChat SDK 側で直っている版では、番号の振り直しも行いません。

## 影響する範囲

- **Unity エディタの中だけ**で働きます。アップロードしたアバターの動作は変わりません。
- SPS を使っていないアバターも含めて、プレイモードで動くすべての Contact に働きます。

## 補正をやめる

**Tools → Contacts Play Mode Fixes → Enabled** のチェックを外すと、すべての補正をやめます。もう一度チェックを入れると元に戻ります。

これは Unity エディタ（PC）全体の設定で、アバターやプロジェクトには保存されません。プレイモード中は切り替えられません。

:::note
補正をやめると、プレイモードでの SPS の動作確認は正しくできなくなります。
:::
