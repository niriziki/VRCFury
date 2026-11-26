---
title: プレイモードでの動作確認
sidebar:
  order: 7
---

Unity のプレイモードに入ると、SPS for NDMF はシーンにある Plug / Socket を組み立てて、その場で動く状態にします。アップロードしなくても、エディタ上で見た目や当たり方を確かめられます。

## アバターの外に置いたものも動きます

アバターに付けた Plug / Socket はもちろん、**アバターの外**（シーンに直接置いたオブジェクトなど）に付けた Plug / Socket も、プレイモード中は同じように組み立てられます。小物やギミック単体で試したいときに使えます。

プレイモードを抜けると、組み立てられたものは消えて元の状態に戻ります。シーンに何かが残ることはありません。

## プレイモードでの Contact の補正

SPS は、触れてきた相手が自分か他のアバターかや、相手の大きさ・距離・速さを Contact で調べて動きます。プレイモードではこれらが正しく伝わらないことがあるため、SPS for NDMF と一緒に入る [Contacts Play Mode Fixes](/contacts-playmode-fixes/overview/) が補います。

補う内容と、補正をやめる方法は [Contacts Play Mode Fixes](/contacts-playmode-fixes/overview/) のページを参照してください。
