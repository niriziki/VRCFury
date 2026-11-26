# Contacts Play Mode Fixes

Unity のプレイモードで VRChat の Contact が正しく働くようにするエディタ拡張。アップロードしたアバターには影響しない。

## 直すもの

| 対象 | 内容 |
|---|---|
| VRChat SDK | Contact のプレイヤー ID を、アバターごとの正の番号にする（SDK 側で直っている版では何もしない） |
| Gesture Manager | Contact と PhysBone のプレイヤー ID を上書きさせない |
| Gesture Manager | Contact Receiver の追加出力（相手の大きさ・距離・速度など）をアニメーターへ届ける |
| Av3Emulator | Contact Receiver の追加出力をアニメーターへ届ける |

Gesture Manager や Av3Emulator が入っていないプロジェクトでは、その分は何もしない。

## 設定

`Tools/Contacts Play Mode Fixes/Enabled` のチェックを外すと、すべての補正をやめる。Unity エディタ（PC）全体の設定で、プレイモード中は切り替えられない。
