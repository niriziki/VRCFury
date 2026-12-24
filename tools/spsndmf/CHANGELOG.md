# Changelog

All notable changes to **SPS for NDMF** (`net.nrzk.spsndmf`) are documented here.

**SPS for NDMF** の主な変更点を記録します。各項目は英語・日本語を併記しています。

Only versions that have a published release are listed.

公開リリースのあるバージョンのみを掲載しています。

## [1.1442.4] - 2026-12-24
Everything in this version concerns **Allow Editing on Prefab Instances**, which is off by default, and **Migrate Project Data**.

このバージョンの変更は、すべて **Allow Editing on Prefab Instances**（既定ではオフ）と **Migrate Project Data** に関するものです。

### Fixed / 修正
- Fixed **Migrate Project Data** losing values that prefab instances override. It could happen with prefab variants, with prefabs placed inside other prefabs, and with scenes that are listed in the Hierarchy but not loaded. The command could also leave overrides of actions that nobody had made. It now works out everything it will rewrite before it writes anything, checks every component after saving, and puts every file back to its state before the migration when saving fails or a component does not match.

  **Migrate Project Data** が、プレハブインスタンスでオーバーライドしていた値を失うことがある問題を修正しました。プレハブバリアント、ほかのプレハブの中に置いたプレハブ、Hierarchy に並んでいるがロードされていないシーンで起きることがありました。誰も加えていないアクションのオーバーライドが残ることもありました。書き換える内容を、書き換える前にすべて調べるようにしました。保存したあとにすべてのコンポーネントを確かめ、保存の失敗や食い違いがあれば、すべてのファイルを移行前の状態に戻します。
- Fixed **Migrate Project Data** passing over SPS Sockets whose light offset and guided path tangents are still stored in the old world units. They were treated as up to date.

  **Migrate Project Data** が、ライトのオフセットやガイドパスの接線を古いワールド単位のまま保存している SPS Socket を、移行せずに見過ごす問題を修正しました。最新の形式として扱われていました。
- Fixed values that prefab instances override being lost when a prefab with data in an old format was opened in Prefab Mode while **Allow Editing on Prefab Instances** was on.

  **Allow Editing on Prefab Instances** がオンのとき、古い形式のデータを持つプレハブを Prefab モードで開くと、プレハブインスタンスでオーバーライドしていた値が失われることがある問題を修正しました。
- Depth Animations can no longer be added, removed or reordered on a prefab instance, only in the prefab itself. After such a change, editing the actions in the prefab could leave the component on the instance unreadable. An instance that was already changed this way in an earlier version stays at risk. To clear it, right-click the component in the Inspector and choose **Modified Component > Revert**, which discards every change made to that component on the instance.

  Depth Animations の項目の追加・削除・並べ替えを、プレハブインスタンスではできないようにし、元のプレハブでのみ行えるようにしました。プレハブインスタンスで行うと、あとで元のプレハブのアクションを変えたときに、プレハブインスタンスのコンポーネントを読み込めなくなることがあったためです。以前のバージョンですでに追加・削除・並べ替えをしたプレハブインスタンスには、この恐れが残っています。解消するには、インスペクタでコンポーネントを右クリックし、**Modified Component > Revert** を選んでください。そのプレハブインスタンスでそのコンポーネントに加えた変更は、すべて破棄されます。

### Changed / 変更
- **Migrate Project Data** shows how many prefabs, scenes and components it will rewrite, and asks again before it writes anything.

  **Migrate Project Data** は、書き換えるプレハブ・シーン・コンポーネントの数を表示し、書き換える前にもう一度確認します。
- If Unity quits while **Migrate Project Data** is saving, the next start asks whether to put the files back to their state before the migration.

  **Migrate Project Data** の保存中に Unity が終了した場合、次に Unity を開いたときに、移行前の状態に戻すかどうかを尋ねます。
- **Migrate Project Data** does not start in Play mode, while a prefab is open in Prefab Mode, or when a file it has to rewrite is read-only.

  **Migrate Project Data** は、Play モード中、プレハブを Prefab モードで開いている間、書き換える対象に読み取り専用のファイルがあるときは、開始しません。
- A component that cannot be migrated no longer stops the whole run. That component, and every component that comes from the same prefab, are left as they are, and the rest is migrated.

  移行できないコンポーネントがあっても、全体を中止しなくなりました。そのコンポーネントと、同じプレハブに由来するコンポーネントをそのままにして、残りを移行します。
- **Allow Editing on Prefab Instances** can be turned off only when no prefab instance still overrides a value of an SPS component. Turning it off with overrides left would lose them at the next update that changes the data format.

  **Allow Editing on Prefab Instances** をオフに戻せるのは、SPS コンポーネントの値をオーバーライドしているプレハブインスタンスが 1 つも残っていないときだけになりました。残ったままオフにすると、次にデータ形式が変わる更新で、その値が失われるためです。

## [1.1442.3] - 2026-12-18
### Changed / 変更
- SPS no longer stops the build when the avatar has more than 256 contacts or more than 8192 expression parameters. SPS runs before Modular Avatar and the other tools in the build, so what it counted was the avatar before they changed it, not the avatar that is uploaded. The warning dialog that the same check showed in Play mode and in other builds that are not an upload no longer appears either.

  アバターの Contact が 256 個を超える場合や、Expression Parameters が 8192 個を超える場合に、SPS がビルドを止めないようにしました。SPS は Modular Avatar などビルド中の他のツールより前に動くため、数えていたのはそれらのツールが変更する前のアバターで、アップロードされるアバターではありませんでした。同じ検査が、Play モードなどアップロード以外のビルドのときに出していた警告ダイアログも出なくなります。

## [1.1442.2] - 2026-12-08
### Fixed / 修正
- Fixed the Unity editor crashing during startup on Linux.

  Linux で Unity エディタが起動中にクラッシュする問題を修正しました。

## [1.1442.1] - 2026-12-01
### Fixed / 修正
- Fixed locomotion and hand gestures not playing on an avatar that has an SPS Plug with **Enable Deformation** on and two or more SPS Sockets with a menu toggle.

  **Enable Deformation** がオンの SPS Plug と、メニューのトグルを持つ SPS Socket 2つ以上の両方があるアバターで、歩行などの移動のアニメーションとハンドジェスチャーが再生されない問題を修正しました。
- Fixed SPS actions stopping the avatar's own animations. When a Depth Animation or an Active Animation moved something that the avatar's own FX layers also animate (a blendshape, an object toggle and so on), the avatar's own animation of it had no effect, even while the SPS action was not active. The layer in which SPS keeps the initial values is now placed at the bottom of FX, as VRCFury does.

  SPS のアクションが、アバター自身のアニメーションを効かなくする問題を修正しました。Depth Animations や Active Animation が動かすもの（ブレンドシェイプ、オブジェクトの表示など）を、アバター自身の FX のレイヤーでも動かしている場合、SPS のアクションが働いていない間も、アバター側のアニメーションが効きませんでした。SPS が初期値を持たせているレイヤーを、VRCFury と同じく FX の一番下に置くようにしました。
- Fixed an SPS action switching off one of the avatar's own FX layers. This happened once a Depth Animation or an Active Animation had played and stopped an animation clip that contains finger poses together with something else, such as a blendshape or an object toggle. The toggles and expressions in that layer then stopped working.

  SPS のアクションが、アバター自身の FX のレイヤーの1つを無効にしてしまう問題を修正しました。指のポーズと、それ以外のもの（ブレンドシェイプ、オブジェクトの表示など）の両方を含むアニメーションクリップを Depth Animations や Active Animation が一度再生して止めると起き、そのレイヤーのトグルや表情が効かなくなっていました。
- Fixed SPS reverting the avatar's own tracking control every few seconds. When an avatar had an SPS action that uses **Disable Blinking**, **Disable Visemes** or an animation clip with a humanoid pose, SPS set the tracking of the body parts used by those actions again on a timer, which undid what the avatar's own animations had set for the same parts. SPS now changes tracking only when such an action starts or stops.

  SPS が、アバター自身のトラッキングの切り替えを数秒ごとに元へ戻してしまう問題を修正しました。**Disable Blinking**・**Disable Visemes**、または体の動き（Humanoid のポーズ）を含むアニメーションクリップを使う SPS のアクションがあるアバターでは、それらのアクションが使う部位のトラッキングを SPS が一定時間ごとに設定し直しており、アバター自身のアニメーションが同じ部位に行った切り替えが打ち消されていました。SPS がトラッキングを切り替えるのは、アクションの開始時と終了時だけになりました。
- Fixed changes that other tools make to a plug's material during the build not reaching the plug. SPS puts patched copies of the materials on the plug, and tools that run later in the build (Modular Avatar Material Swap, and NDMF tools that rewrite materials) could not tell which material a copy was made from. SPS now records this in NDMF, so those tools find the copies. The copies SPS makes on other renderers are recorded as well.

  他のツールがビルド中に Plug のマテリアルへ加える変更が、Plug に届かない問題を修正しました。SPS は Plug のマテリアルをパッチ済みの複製に差し替えますが、ビルドの後の段階で動くツール（Modular Avatar の Material Swap や、マテリアルを書き換える NDMF ツール）からは、複製がどのマテリアルから作られたものか分かりませんでした。SPS がこの対応を NDMF に記録するようにしたので、これらのツールが複製を見つけられます。SPS が Plug 以外のレンダラーに作る複製も、同じように記録します。
- Fixed an SPS Plug not deforming when a Modular Avatar Material Setter or Material Swap that has no condition puts a material on it.

  条件の無い（常に適用される）Modular Avatar の Material Setter / Material Swap が SPS Plug にマテリアルを載せると、Plug が変形しなくなる問題を修正しました。
- Fixed the avatar being left broken in Play mode when the SPS build stops with an error. The avatar lost the humanoid setup of its Animator, so locomotion and hand gestures did not play, and the half-built SPS parts were left on it. The avatar now stays as it was and nothing of SPS is added to it. The error is shown in NDMF Console as before.

  SPS のビルドがエラーで止まったとき、Play モードのアバターが壊れた状態で残る問題を修正しました。Animator の Humanoid の設定が外れたままになって歩行などの移動のアニメーションとハンドジェスチャーが再生されず、作りかけの SPS の部品もアバターに残っていました。アバターは元のまま保たれ、SPS の部品は何も追加されなくなりました。エラーはこれまでどおり NDMF Console に表示されます。
- SPS runs before Modular Avatar, and it treated a plug or socket by where it sat before Modular Avatar moved it. The following now go by where it ends up.
  - An SPS Plug that Bone Proxy or Replace Object attaches to a bone of another mesh, such as a plug object placed outside the armature and attached to a bone of the body, now finds that mesh and limits itself to the part that follows that bone. Before, the build failed because no mesh was found, and when the mesh was set by hand, the whole mesh was treated as the plug. The inspector and the scene gizmo find the mesh the same way.
  - The length and radius of such a plug are measured at the position and rotation that Bone Proxy gives it, not where it sits in the scene.
  - A socket or plug that is moved under the head keeps its size in the wearer's own view, where VRChat shrinks the head, like one placed under the head from the start.
  - A socket or plug that is moved into a PhysBone chain is kept out of that PhysBone, like one placed there from the start, so it no longer sways as a bone of it.
  - A zero, negative or non-uniform scale above the place a socket or plug is moved to is reported as a build error, like one placed there from the start.

  SPS は Modular Avatar より前に動くため、Plug / Socket を Modular Avatar が移動する前の配置で扱っていました。次の点を、移動した後の配置で扱うようにしました。
  - Bone Proxy や Replace Object で別のメッシュのボーンへ付ける SPS Plug（アーマチュアの外に置き、体のボーンへ付ける Plug など）が、そのメッシュを見つけ、そのボーンに追従する部分だけを対象にするようになりました。これまでは、メッシュが見つからずビルドがエラーになり、メッシュを手で指定してもメッシュ全体が Plug として扱われていました。インスペクターとシーン上のギズモも、同じようにメッシュを見つけます。
  - この Plug の長さ・太さを、シーン上の位置ではなく、Bone Proxy が合わせた後の位置と向きで測るようになりました。
  - 頭の下へ移動する Socket / Plug が、最初から頭の下に置いた場合と同じく、自分の視点（VRChat が頭を縮める視点）でも大きさを保つようになりました。
  - PhysBone の鎖の中へ移動する Socket / Plug が、最初からそこに置いた場合と同じく、その PhysBone の対象から外れるようになりました。PhysBone の骨として揺れることがなくなります。
  - 移動先の親に、ゼロ・負・X/Y/Z が一致しないスケールがある場合、最初からそこに置いた場合と同じく、ビルドエラーになるようになりました。
- Fixed a deforming SPS Plug losing the bounds that SPS widens for it, which keep it drawn while it bends. They were lost when Modular Avatar Mesh Settings set the bounds of the plug's renderer, and they were not used when **Update When Offscreen** was on for that renderer. SPS now applies them after Modular Avatar and turns **Update When Offscreen** off on the plug's renderer, as VRCFury does.

  変形する SPS Plug のために SPS が広げるバウンズ（曲がっている間も描画され続けるようにするもの）が効かなくなる問題を修正しました。Modular Avatar の Mesh Settings が Plug のレンダラーのバウンズを設定している場合は上書きされ、そのレンダラーの **Update When Offscreen** がオンの場合は使われていませんでした。SPS はバウンズを Modular Avatar の後に設定し、VRCFury と同じく Plug のレンダラーの **Update When Offscreen** をオフにするようになりました。
- Fixed SPS Plugs and SPS Sockets placed outside an avatar not being set up in Play mode on a PC where VRCFury had been turned off for Play mode in VRCFury's own settings. SPS for NDMF has no menu for that setting, so it could not be turned back on. The setting is now ignored.

  以前 VRCFury の設定で「Play モードでは VRCFury を使わない」ようにしたことがある PC で、アバターの外に置いた SPS Plug / SPS Socket が Play モードで組み立てられない問題を修正しました。SPS for NDMF にはこの設定を切り替えるメニューが無く、元に戻せませんでした。この設定を見ないようにしました。

### Added / 追加
- The build now reports an error when vertices are added to or removed from the mesh of an SPS Plug after SPS has processed it, for example by a Modular Avatar Shape Changer that always deletes part of that mesh. The deformation of such a plug was broken before, without any message.

  SPS Plug のメッシュの頂点が、SPS の処理の後で増減した場合（常にオンの Modular Avatar Shape Changer がそのメッシュの一部を削除する場合など）、ビルドがエラーになるようになりました。これまでは、何も表示されないまま Plug の変形が崩れていました。
- A warning is now shown in NDMF Console when an SPS Plug or SPS Socket uses the **Disable Hand Controls** or **World Drop** action, including inside a Smooth Loop or Flipbook Builder action. These actions have no effect in SPS for NDMF.

  SPS Plug / SPS Socket が **Disable Hand Controls** または **World Drop** のアクションを使っている場合（Smooth Loop や Flipbook Builder の中にある場合を含む）、NDMF Console に警告が表示されるようになりました。これらのアクションは SPS for NDMF では効きません。
- A warning is now shown in NDMF Console when an avatar has SPS Plugs or SPS Sockets of VRCFury Stub that nothing converts, for example because SPSNDMF Migrator is not installed. They were ignored before, without any message.

  VRCFury Stub の SPS Plug / SPS Socket が変換されないまま残っている場合（SPSNDMF Migrator が入っていないときなど）、NDMF Console に警告が表示されるようになりました。これまでは、何も表示されないまま無視されていました。

## [1.1442.0] - 2026-11-14
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1442.0, the last version of SPS2.

  同梱の VRCFury ソースを、SPS2 の最終版である上流 1.1442.0 に更新しました。
- The internal names of the parameters SPS creates (such as `VF45_Anal` or `VF36_disableDepth`) change their number. Because of this, the saved SPS menu options (such as the "ghost" plug fixes) go back to their default once, and OSC apps that watch these names need to be set up again. The haptics parameters (`OGB/...`) are not affected (upstream change).

  SPS が作るパラメーターの内部名（`VF45_Anal`・`VF36_disableDepth` など）の番号が変わります。このため、保存される SPS メニューの設定（「ghost」プラグ対策など）が一度初期値に戻ります。これらの名前を監視している OSC アプリは設定し直す必要があります。触覚のパラメーター（`OGB/...`）は変わりません（上流の変更）。
- VRChat SDK 3.10.6 beta versions are no longer supported. Use VRChat SDK 3.10.6 or later, or 3.10.5 or earlier (upstream change).

  VRChat SDK 3.10.6 のベータ版には対応しなくなりました。VRChat SDK 3.10.6 以降、または 3.10.5 以前を使ってください（上流の変更）。

## [1.1436.0] - 2026-11-01
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1436.0.

  同梱の VRCFury ソースを上流 1.1436.0 に更新しました。
- **If an avatar has several SPS Plugs or SPS Sockets with the same name**, the second and later ones are now numbered `Name_2`, `Name_3` instead of `Name1`, `Name2`. Their menu names and their haptics parameter names (such as `OGB/Pen/Name1`) change with this, so OSC apps that watch the old names need to be set up again, and the saved menu toggle of those sockets may go back to its default. Avatars without duplicate names are not affected (upstream change).

  **同じ名前の SPS Plug / SPS Socket が同じアバターに複数ある場合**、2個目以降の番号の付け方が `Name1`・`Name2` から `Name_2`・`Name_3` に変わります。これに伴ってメニューの項目名と触覚のパラメーター名（`OGB/Pen/Name1` など）も変わるので、以前の名前を監視している OSC アプリは設定し直す必要があります。また、該当する Socket のメニューのトグルは保存値が初期値に戻ることがあります。名前が重複していないアバターには影響しません（上流の変更）。

### Fixed / 修正
- Fixed SPS for NDMF failing to compile with VRChat SDK 3.10.6 (upstream change).

  VRChat SDK 3.10.6 で SPS for NDMF がコンパイルエラーになる問題を修正しました（上流の変更）。
- Fixed the VRChat SDK reporting a valid menu icon on an SPS Socket as invalid (upstream change).

  SPS Socket に設定した正常なメニューアイコンを、VRChat SDK が不正と判定する問題を修正しました（上流の変更）。
- Fixed the inspector becoming slow when an avatar has many SPS Plugs and SPS Sockets (upstream change).

  SPS Plug や SPS Socket が多いアバターで、インスペクターの動作が重くなる問題を修正しました（上流の変更）。

## [1.1434.0] - 2026-10-31
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1434.0.

  同梱の VRCFury ソースを上流 1.1434.0 に更新しました。

### Fixed / 修正
- Fixed SPS patching shaders that contain a Universal Render Pipeline SubShader alongside the built-in one, such as the latest Silent's Cel Shading Shader. SPS now patches only the built-in SubShader, which is the one VRChat uses (upstream change).

  最新の Silent's Cel Shading Shader のように、Built-in 用と Universal Render Pipeline 用の両方の SubShader を持つシェーダーのパッチを修正しました。SPS は、VRChat が使う Built-in 用の SubShader だけをパッチします（上流の変更）。
- Fixed the triangles on the component header in the inspector being drawn crooked (upstream change).

  インスペクターのコンポーネントヘッダーの三角形が、まっすぐ描画されなかった問題を修正しました（上流の変更）。

## [1.1430.0] - 2026-10-02
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1430.0.

  同梱の VRCFury ソースを上流 1.1430.0 に更新しました。

### Fixed / 修正
- Fixed SPS patching shaders such as Poiyomi Pro 11 incorrectly when a pass contains a shader program whose braces only balance under preprocessor conditions. SPS read such a pass as running on into the passes after it, and could leave the pass that actually draws the mesh unpatched (upstream change).

  Poiyomi Pro 11 などで、プリプロセッサの条件によって波括弧の対応が変わるシェーダープログラムをパスに含むシェーダーを、SPS が正しくパッチできなかった問題を修正しました。そのパスが後続のパスまで続いていると読み取られ、メッシュを実際に描画するパスがパッチされないことがありました（上流の変更）。
- Fixed shaders patched by an earlier version of SPS for NDMF being reused after an update, so that fixes to how shaders are patched did not reach shaders already patched in the project until the generated shader folder was deleted by hand. Each shader is now patched again once, on the first build after updating.

  以前のバージョンの SPS for NDMF でパッチしたシェーダーが更新後も使い回され、シェーダーのパッチ方法の修正が、プロジェクトにパッチ済みのシェーダーには生成先のフォルダを手で消すまで反映されなかった問題を修正しました。更新後の最初のビルドで、各シェーダーが一度だけパッチし直されます。

## [1.1429.3] - 2026-09-26
### Added / 追加
- Tools that show how many synced parameter bits an avatar uses before upload, such as Modular Avatar's parameter usage view, now count the parameters **SPS Socket** and **SPS Plug** add: each socket's menu toggle and the avatar-wide SPS options. The actual names are only decided during the build, so these tools see hidden placeholder names that do not appear in parameter selection lists.

  Modular Avatar のパラメータ使用状況表示など、アップロード前に同期パラメータの使用ビット数を表示するツールで、**SPS Socket** と **SPS Plug** が追加するパラメータ（ソケットごとのメニューのトグルと、アバター全体の SPS 設定）も数えられるようになりました。実際のパラメータ名はビルド時に決まるため、これらのツールには仮の名前で伝えています。仮の名前は、パラメータを選ぶ一覧には表示されません。

## [1.1429.2] - 2026-09-25
### Changed / 変更
- The scene view now shows the gizmos of **SPS Plug** and **SPS Socket** only for the selected object and its children, instead of for every plug and socket in the scene. To show them all the time as in VRCFury, uncheck **Tools/SPSNDMF/Settings/Show SPS Gizmos Only When Selected**.

  Scene ビューで **SPS Plug** と **SPS Socket** のギズモを、シーン内のすべてではなく、選択しているオブジェクトとその子にあるものだけ表示するようにしました。VRCFury と同じく常に表示したい場合は、**Tools/SPSNDMF/Settings/Show SPS Gizmos Only When Selected** のチェックを外してください。

## [1.1429.1] - 2026-09-24
### Fixed / 修正
- Fixed the **Record** button of an **Animation Clip** action leaving the avatar disabled, and its "(VRCFury Recording Copy)" object in the scene, after the recording stopped. As in VRCFury, the avatar is re-enabled and the copy removed when recording ends, and the recorded clip is saved with paths relative to the component's object.

  **Animation Clip** アクションの **Record** ボタンで録画を止めた後、アバターが無効化されたままになり「(VRCFury Recording Copy)」オブジェクトがシーンに残る問題を修正しました。VRCFury と同様に、録画の終了時にアバターが再び有効になり、コピーは削除され、録画したクリップはコンポーネントのオブジェクトを基準にしたパスで保存されます。

## [1.1429.0] - 2026-09-10
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1429.0.

  同梱の VRCFury ソースを上流 1.1429.0 に更新しました。
- SPS now skips its data passes when the render target is too small to hold 20 socket slots, instead of rendering into a grid that cannot fit them (upstream change). This is about the size of the render target, not the number of sockets you have set up.

  描画ターゲットが小さすぎてソケット用のスロットを 20 個確保できない場合、SPS はその描画ターゲットへの処理を中断するようになりました。これまでは収まらないグリッドに描画していました（上流の変更）。ソケットの設定数ではなく、描画先の大きさの話です。
- Removed inherited VRCFury hook code that SPS for NDMF never used. It still looked up Unity and VRCSDK internals on every script reload and could log "VRCFury failed to find hook into some parts of Unity properly" on newer Unity or SDK versions; that lookup and warning are gone.

  SPS for NDMF では使っていなかった VRCFury 由来のフックのコードを取り除きました。これらはスクリプトのリロードごとに Unity や VRCSDK の内部を探索し、新しい Unity や SDK では「VRCFury failed to find hook into some parts of Unity properly」という警告を出すことがありましたが、この探索と警告はなくなります。

## [1.1426.3] - 2026-09-01
### Fixed / 修正
- Fixed **Set an FX Float** doing nothing. Depth Animations, Active Animations and Post-Bake Actions all accepted the action, and the parameter simply never moved. The same fix covers an **Animation Clip** action whose clip animates an animator parameter directly.

  **Set an FX Float** が何も起きなかった問題を修正しました。Depth Animations・Active Animations・Post-Bake Actions のいずれでもアクションは設定できるのに、パラメータがまったく動かない状態でした。アニメーターのパラメータを直接動かすクリップを **Animation Clip** アクションに指定していた場合も、同じ理由で効かなかったのが直ります。
- Fixed plugs and sockets placed under the head bone (a mouth socket, for example) having the objects SPS bakes for them shrink along with the head in your own first-person view. They are now excluded from first-person head hiding, as they are in VRCFury.

  Plug や Socket を頭ボーンの下に置いている場合（口の Socket など）、SPS が生成するオブジェクトが一人称視点で頭と一緒に縮んでしまう問題を修正しました。VRCFury と同様に、一人称の頭部非表示の対象から外れます。
- Fixed the scale compensation for the deprecated **(Deprecated) Auto-configure Poiyomi TPS** option on plugs, which did not run at all and, once running, did not follow the avatar's scale while in-game.

  Plug の **(Deprecated) Auto-configure Poiyomi TPS** に対するスケール補正を修正しました。これまでまったく実行されておらず、実行されるようにした後もゲーム中のアバターのスケール変更に追従しない状態でした。
- Fixed an edited shader not taking effect when the edit left the file exactly the same size. The previously patched shader was reused, and the only way out was deleting the generated shader folder by hand.

  シェーダーを編集してもファイルサイズが変わらなかった場合に、編集が反映されない問題を修正しました。以前パッチしたシェーダーが使い回され、生成先のフォルダを手で消すまで直りませんでした。
- Fixed error dialogs no longer naming the method and line inside SPS for NDMF where the error came from.

  エラーダイアログに、SPS for NDMF 側のどのメソッド・行で起きたのかが出なくなっていた問題を修正しました。

### Added / 追加
- The build now warns in the NDMF Console when a parameter SPS drives with an animation is still marked **Synced** in the avatar's Expression Parameters. Such a parameter is overwritten locally on every client, so syncing it only spends parameter budget.

  SPS がアニメーションで動かしているパラメータが、アバターの Expression Parameters で **Synced** のままになっている場合に、NDMF Console へ警告を出すようになりました。この種のパラメータは各クライアントでローカルに上書きされるため、同期してもパラメータ容量を消費するだけです。

## [1.1426.2] - 2026-08-28
### Fixed / 修正
- Fixed a build error when MA Replace Object replaces an SPS plug or its mesh: the build now skips converting that plug's external animations (with a console warning) instead of failing.

  MA Replace Object で SPS Plug やそのメッシュを置き換えているとビルドがエラーで止まる問題を修正しました。該当 Plug の外部アニメーション変換はスキップされ（コンソールに警告が出ます）、ビルドは継続します。
- Fixed on/off style animations targeting the plug or its mesh (animations of properties without in-between values, such as visibility toggles) turning into smoothly interpolated curves after the build. They used to lose their stepped switching and could take unintended in-between states between keys. Plugs on static meshes are covered too.

  Plug やそのメッシュに対する ON / OFF 切り替えのアニメーション（表示の切り替えなど、中間値を持たないプロパティのアニメーション）が、ビルド後になめらかな補間に変わってしまう問題を修正しました。これまでは切り替わりが階段状ではなくなり、キーの間で意図しない中間状態を取ることがありました。静止メッシュの Plug も対象です。
- Fixed one of the curves disappearing entirely from the built avatar when a clip generated by another tool stacks two kinds of curves on the same property. The affected curve is now kept, but the stacked one is not converted for SPS (if it was a curve that drives SPS features, that effect will not work).

  他のツールが生成した特殊なアニメーション（同じプロパティに2種類のカーブが重なっているもの）があると、片方のカーブがビルド後に丸ごと消えていた問題を修正しました。該当するカーブは消えずに残りますが、重なっている側のカーブには SPS の変換が適用されません（SPS 関連の操作をするカーブだった場合、その効果は働きません）。

### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1426.0. Notable SPS changes:
  - SPS material patching was reworked to support more shaders (for example shaders whose vertex programs SPS previously could not handle), and reports clearer error messages when patching fails.
  - Post-Bake Actions on SPS Plugs now also run on Android (Quest) builds.
  - SPS sockets using legacy lights now pass their light info to SPS correctly (upstream fix).
  - The Green Screen Fix component now uses a more standard grabpass restoration, which may fix it on Linux editors (upstream change).
  - The legacy (light-based) socket type list gained **One-Way Ring**, matching the normal socket types.

  同梱の VRCFury ソースを上流 1.1426.0 に更新しました。SPS 関連の主な変更：
  - SPS のマテリアルパッチ処理が改修され、これまでパッチできなかったシェーダー（頂点プログラムの形が特殊なものなど）にも対応しました。パッチに失敗した場合のエラーメッセージも分かりやすくなりました。
  - SPS Plug の Post-Bake Actions が Android（Quest）ビルドでも実行されるようになりました。
  - レガシーライトを使う SPS Socket のライト情報が SPS に正しく渡るようになりました（上流修正）。
  - Green Screen Fix コンポーネントがより標準的な grabpass 復元方式になり、Linux エディタでの動作が改善する可能性があります（上流の変更）。
  - レガシー（ライト式）ソケットのタイプに、通常タイプと同じ **One-Way Ring** が追加されました。

## [1.1419.1] - 2026-08-27
### Fixed / 修正
- Animations you author yourself (in the avatar's own FX layer or brought in with MA Merge Animator) can now control SPS plug features. Previously these animations were silently ignored, so for example toggling **Animated Toggle** from the expressions menu did not stop the deformation. Now working:
  - **Animated Toggle**: animating the checkbox pauses and resumes SPS deformation.
  - Animating SPS material properties (such as `material._SPS_Enabled`) on the plug mesh.
  - **Animated blendshapes to keep while deforming**: registered blendshapes stay animatable during deformation.
  - Material-swap animations on the plug mesh: the swapped-in material is now SPS-enabled too, so deformation survives the swap.
  - Animating the legacy TPS toggle (`material._TPS_AnimatedToggle`) on the plug mesh.

  自作のアニメーション（アバター自身の FX レイヤーや MA Merge Animator で持ち込んだもの）から SPS Plug の機能を操作できるようになりました。これまでこれらのアニメーションは黙って無視されており、たとえば Ex メニューから **Animated Toggle** をオフにしても変形が止まりませんでした。以下が動作するようになります：
  - **Animated Toggle**：チェックボックスのアニメーションで SPS の変形を一時停止・再開できます。
  - Plug メッシュの SPS マテリアルプロパティ（`material._SPS_Enabled` など）の直接アニメーション。
  - **Animated blendshapes to keep while deforming**：登録したブレンドシェイプが変形中もアニメーションで動かせます。
  - Plug メッシュのマテリアル差し替えアニメーション：差し替え先のマテリアルにも SPS が適用され、差し替え後も変形が維持されます。
  - Plug メッシュの旧 TPS トグル（`material._TPS_AnimatedToggle`）のアニメーション。

### Known limitations / 既知の制限
- If the plug's GameObject starts hidden (inactive) and is only shown by an animation, the automatic scale detection may not run and the deformation depth can be wrong. Keep the plug object active and use **Animated Toggle** to pause deformation instead.

  Plug の GameObject を最初から非表示（非アクティブ）にしておき、アニメーションで表示に切り替える構成では、スケール自動検出が働かず変形の深さが正しくならないことがあります。Plug オブジェクトはアクティブのままにし、変形を止めたい場合は **Animated Toggle** を使ってください。
## [1.1419.0] - 2026-08-21
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1419.0.

  同梱の VRCFury ソースを上流 1.1419.0 に更新しました。
- When an SPS component sits under an object with non-uniform scale, the build error now lists every offending object and its scale at once, instead of only the first one (upstream change).

  SPS コンポーネントが不均一なスケール（X・Y・Z が一致しない）のオブジェクトの下にある場合、ビルドエラーに該当するオブジェクトとスケールがまとめて一覧表示されるようになりました。これまでは最初の1件だけでした（上流の変更）。

## [1.1416.1] - 2026-08-11
### Added / 追加
- SPS Sockets and Plugs can now be edited directly on a prefab instance, instead of only inside the original prefab. This is off by default and is turned on from **Tools > SPSNDMF > SPS > Allow Editing on Prefab Instances**. See the documentation for what it costs.

  SPS Socket / Plug を、元のプレハブを開かずにプレハブインスタンス上で直接編集できるようになりました。既定ではオフで、**Tools > SPSNDMF > SPS > Allow Editing on Prefab Instances** から有効にします。引き換えになるものはドキュメントを参照してください。
- **Tools > SPSNDMF > SPS > Migrate Project Data** migrates every prefab and every instance in the project to the current data format in one pass, keeping the settings each instance overrides. It is only needed while the above setting is on.

  **Tools > SPSNDMF > SPS > Migrate Project Data** は、プロジェクト内のすべてのプレハブとインスタンスを現在のデータ形式へ一度に移行します。各インスタンスが上書きしている設定は保持されます。上記の設定がオンのときにのみ必要です。

### Changed / 変更
- Nothing changes unless you turn the new setting on. With it off, SPS behaves exactly as before; only the two menu items above are added.

  新しい設定をオンにしない限り、動作は一切変わりません。オフのままなら SPS はこれまでどおりで、増えるのは上記のメニュー項目2つだけです。

## [1.1416.0] - 2026-08-10
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1416.0.

  同梱の VRCFury ソースを上流 1.1416.0 に更新しました。
- Removed the "Enable SPS contacts in play mode" setting added in 1.1408.2. It was based on a wrong assumption: VRChat contacts do interact in play mode without it, so the setting never did anything. Nothing changes for you, and SPS keeps reacting in play mode.

  1.1408.2 で追加した「Enable SPS contacts in play mode」の設定を削除しました。VRChat のコンタクトはこの設定が無くてもプレイモードで反応するため、この設定は何もしていませんでした（追加時の前提が誤っていました）。動作に変化はなく、プレイモードでも SPS はこれまでどおり反応します。

- A build now stops with an error if an SPS component points at an object outside the avatar, including a reference into a prefab asset (upstream change). Such references used to be ignored silently, so a build that used to succeed may now fail. This usually means the component was copied between avatars and needs its reference fixed, or the component removed.

  SPS コンポーネントがアバターの外のオブジェクトを参照している場合、ビルドがエラーで止まるようになりました（上流の変更）。プレハブアセットへの参照も対象です。これまで黙って無視されていたため、通っていたビルドが失敗するようになる場合があります。多くはアバター間でコンポーネントをコピーしたときに起きるもので、参照を直すかコンポーネントを削除してください。

### Fixed / 修正
- SPS Socket markers no longer inherit the object's scale, so sockets on models built at unusual scales (100x and the like) no longer produce enormous bounding boxes (upstream fix).

  SPS Socket のマーカーがオブジェクトのスケールを引き継がなくなり、100倍などの特殊なスケールで作られたモデルでも巨大なバウンディングボックスにならなくなりました（上流修正）。
- Legacy socket light offsets and guided path tangents are now stored in local units instead of world units, so they no longer shift when the object is scaled (upstream fix). Existing sockets are converted automatically the first time they are loaded.

  ソケットの旧形式のライト位置とガイドパスの制御点が、ワールド単位ではなくローカル単位で保存されるようになり、オブジェクトのスケールでずれなくなりました（上流修正）。既存のソケットは最初に読み込まれたときに自動で変換されます。

## [1.1408.2] - 2026-08-10
### Added / 追加
- SPS Plugs and Sockets placed outside an avatar (directly in the scene) now build in play mode too, so a single prop or gadget can be tested on its own. Everything is discarded when you leave play mode.

  アバターの外（シーンに直接置いたオブジェクトなど）に付けた SPS Plug / Socket も、プレイモードで組み立てられるようになりました。小物やギミック単体で動作を確認できます。プレイモードを抜けると元の状態に戻ります。
- VRChat contacts do not interact with each other in play mode, which kept SPS from reacting. All contacts are now made to interact while in play mode. This affects every contact in the editor, not just the ones SPS creates, so it can be turned off from **Tools → SPSNDMF → Settings → Enable SPS contacts in play mode**, and a build in play mode reports it to the NDMF Console.

  VRChat のコンタクトはプレイモードでは互いに反応せず、SPS も動きませんでした。プレイモード中はすべてのコンタクトが互いに反応するようにしました。エディタ全体のコンタクトに影響するため、**Tools → SPSNDMF → Settings → Enable SPS contacts in play mode** でオフにでき、プレイモード中のビルドでは NDMF Console に通知が出ます。

## [1.1408.1] - 2026-08-09
### Fixed / 修正
- SPS Socket's automatic type detection (hole or ring, and where the hand touch zone goes) now looks at where the socket ends up after Modular Avatar moves it. Sockets placed with MA Bone Proxy, Merge Armature or Replace Object were previously judged from their original position in the scene and were often treated as a ring by mistake.

  SPS Socket の自動判定（穴かリングか、手の接触ゾーンの位置）が、Modular Avatar による移動後の位置を見るようになりました。MA Bone Proxy・Merge Armature・Replace Object で配置したソケットは、これまでシーン上の元の位置で判定されてしまい、リングと誤判定されることがありました。

### Added / 追加
- If the same GameObject has more than one SPS Plug or more than one SPS Socket, the build now stops and points at that object in the NDMF Console. Until now duplicated sockets silently produced doubled contacts and duplicated menu entries.

  1つの GameObject に SPS Plug や SPS Socket が2つ以上付いている場合、ビルドを止めて NDMF コンソールから該当オブジェクトを指し示すようにしました。これまで、ソケットの重複はコンタクトやメニュー項目が二重に作られたまま気付けませんでした。

## [1.1408.0] - 2026-08-06
### Changed / 変更
- First stable release. The beta suffix is gone, and the version number now matches the bundled upstream VRCFury release (1.1408.0). Fixes made only in this package raise the patch number (1.1408.1, 1.1408.2, …); picking up a newer upstream moves to that upstream's number. Nothing changed since 0.2.0-beta.13.

  最初の安定版リリースです。beta が外れ、バージョン番号は同梱している上流 VRCFury のバージョン（1.1408.0）と一致するようになりました。本パッケージ独自の修正ではパッチ番号が上がり（1.1408.1、1.1408.2 …）、新しい上流を取り込んだときはその上流のバージョン番号になります。0.2.0-beta.13 からの変更はありません。

## [0.2.0-beta.13] - 2026-08-04
### Changed / 変更
- The published package no longer ships VRCFury's test assemblies or its public API assembly. Neither was ever compiled in this package, so nothing changes at runtime; the download is simply smaller.

  配布パッケージに VRCFury のテスト用アセンブリと公開 API アセンブリを含めないようにしました。どちらも本パッケージではコンパイルされていなかったため動作に変化はなく、ダウンロードサイズが小さくなります。

## [0.2.0-beta.12] - 2026-08-04
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1408.0. SPS baking was reorganised upstream, VRChat's new global PhysBone colliders are used where available, and Unity 6 compatibility was improved.

  同梱の VRCFury ソースを上流 1.1408.0 に更新しました。SPS のベイク処理が上流で整理され、VRChat の新しいグローバル PhysBone コライダーが利用可能な場合は使われるようになり、Unity 6 との互換性が改善されています。
### Fixed / 修正
- Patched SPS shaders are no longer rebuilt on every build. They are now kept in `Assets/ZZZ_GeneratedAssets/spsndmf-shaders` and reused whenever the same shader is patched again, which made a repeat manual bake go from about 33 seconds to about 8 seconds in our test avatar. You can delete that folder at any time; it is recreated on the next build.

  パッチ済みの SPS シェーダーが毎回のビルドで作り直されていた問題を修正しました。`Assets/ZZZ_GeneratedAssets/spsndmf-shaders` に保存され、同じシェーダーであれば再利用されます。検証アバターでは2回目以降の手動ビルドが約33秒から約8秒に短縮されました。このフォルダはいつ削除しても構いません（次のビルドで作り直されます）。
- Fixed the weight of the animator layers that SPS adds to the Action playable layer being changed during the merge with Modular Avatar.

  SPS が Action プレイアブルレイヤーに追加するアニメーターレイヤーの重みが、Modular Avatar との統合時に変わってしまう問題を修正しました。
- lilToon materials no longer produce a shader error when SPS patches them (upstream fix).

  lilToon のマテリアルに SPS のパッチを当てたときにシェーダーエラーが出る問題を修正しました（上流修正）。
- SPS deformation is no longer injected into shadow caster and meta passes, so shadows and lightmap baking are unaffected by plug deformation (upstream fix).

  影を落とすパスとメタパスに SPS の変形処理が入らなくなり、影やライトマップのベイクがプラグの変形の影響を受けなくなりました（上流修正）。
- Material swaps now work correctly on plugs whose mesh was auto-rigged by SPS (upstream fix).

  SPS による自動リグが行われたメッシュのプラグで、マテリアルの切り替えが正しく動作するようになりました（上流修正）。
- Entering play mode no longer risks crashing Unity while SPS samples plug colors (upstream fix). Note that plug colors are not sampled in play mode as a result; they are still sampled for manual builds and uploads.

  プレイモードに入るときに SPS がプラグの色を読み取ることで Unity がクラッシュしうる問題を修正しました（上流修正）。その代わりプレイモードではプラグの色が読み取られません（手動ビルドとアップロードでは従来どおり読み取られます）。

## [0.2.0-beta.11] - 2026-07-25
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1384.0: faster builds (controller handling and path lookups were reworked upstream), a simplified asset-saving pipeline, and shorter SPS shader compile times when the mesh has no blendshapes.

  同梱の VRCFury ソースを上流 1.1384.0 に更新: ビルドの高速化（コントローラー処理とパス検索が上流で刷新）、アセット保存処理の簡素化、ブレンドシェイプの無いメッシュでの SPS シェーダのコンパイル時間短縮が含まれます。
### Fixed / 修正
- SPS markers no longer lose their mesh during the build (upstream fix).

  ビルド中に SPS マーカーがメッシュを失う問題を修正しました（上流修正）。
- Baked normals and tangents are now scaled correctly with the object's scale (upstream fix).

  ベイクされた法線・接線がオブジェクトのスケールを正しく反映するようになりました（上流修正）。
- SPS options now appear in the root SPS menu even when some sockets are not added to the menu (upstream fix).

  メニューに追加していないソケットがあるときでも、SPS オプションがルートの SPS メニューに入るようになりました（上流修正）。

## [0.2.0-beta.10] - 2026-07-20
### Changed / 変更
- Enabling SPS in play mode no longer turns on Gizmos and Scene Lighting in the scene view. Your scene view settings are left alone. If Scene Lighting happens to be off, a warning is logged instead, because legacy (DPS / TPS / SPS1) sockets cannot deform plugs in the scene view without it. SPS2 sockets are unaffected.

  プレイモードで SPS を有効にしたとき、Scene ビューの Gizmo と Scene Lighting を勝手に ON にしないようになりました。Scene ビューの設定はそのまま維持されます。Scene Lighting が OFF の場合は代わりに警告をログに出します。OFF のままだとレガシー（DPS / TPS / SPS1）ソケットが Scene ビュー上でプラグを変形できないためです。SPS2 のソケットには影響しません。
### Fixed / 修正
- Play mode components (socket gizmos, the scene view control texture cleanup) are no longer dropped when the VRChat SDK is left in a build state. The SDK's build type can stay set even when no build is running, which made SPS behave as if an upload were in progress.

  VRChat SDK がビルド状態のまま残っているときに、プレイモード用のコンポーネント（ソケットのギズモ、Scene ビューの制御用テクスチャの後始末）が失われる問題を修正しました。SDK のビルド種別はビルドが走っていなくても設定されたままになることがあり、その場合 SPS がアップロード中と誤認していました。

## [0.2.0-beta.9] - 2026-07-20
### Fixed / 修正
- Play mode: SPS's internal control texture no longer appears as an overlay in the Scene view, and socket gizmos are shown again. The SPS components responsible for cleaning up that texture were being removed from the avatar before they had a chance to run.

  プレイモード: SPS が内部で使う制御用テクスチャが Scene ビューに重なって表示される問題を修正し、ソケットのギズモも再び表示されるようになりました。そのテクスチャを消す役目の SPS コンポーネントが、動作する前にアバターから削除されていたことが原因です。
- Avatar Optimizer no longer warns that SPS-NDMF components are unknown. Components that the build has already finished with are now removed before Avatar Optimizer runs, and the ones that have to remain are registered with its API, so optimization quality is no longer reduced.

  Avatar Optimizer が SPS-NDMF のコンポーネントを「未知のコンポーネント」として警告しなくなりました。ビルドで役目を終えたコンポーネントは Avatar Optimizer の実行前に削除し、残す必要があるものは Avatar Optimizer の API に登録するようにしたため、最適化の品質が落ちることもなくなります。

## [0.2.0-beta.8] - 2026-07-19
### Added / 追加
- **SPS Menus** component: place the SPS menu anywhere in your avatar's menu, working like a MA Menu Item — the menu position is where you put the object in the menu tree, and the submenu is named after the object. Turning off "Create Parent Menu" expands the SPS menu contents directly into the parent menu (like MA Menu Group). Create one via `GameObject > SPSNDMF > Create SPS Menus`. This solves duplicate parent folders that appeared when the legacy menu path setting (e.g. `Body/SPS`) named an existing Modular Avatar menu.

  **SPS Menus** コンポーネント: MA Menu Item と同じ感覚で、SPS メニューをアバターメニューの好きな場所に配置できます。メニュー内の位置はオブジェクトを置いた場所、サブメニュー名はオブジェクト名で決まります。「Create Parent Menu」をオフにすると、SPS メニューの中身を親メニューに直接展開します（MA Menu Group 相当）。`GameObject > SPSNDMF > Create SPS Menus` から作成できます。従来のメニューパス設定（例 `身体/SPS`）が Modular Avatar の既存メニューと同名の場合に親フォルダが重複する問題の解決策です。
### Changed / 変更
- Updated the bundled VRCFury source to upstream 1.1369.0: build performance improvements and SPS fixes (mesh array indexing, local units for injected parameters, hilt allowance limited to the first socket in a chain, marker interference with camera-trick world systems), plus a new in-editor green screen fix method.

  同梱の VRCFury ソースを上流 1.1369.0 に更新: ビルド性能改善と SPS の修正（メッシュ配列インデックス、注入パラメータのローカル単位、hilt allowance をチェーン先頭ソケットのみに制限、カメラトリック系ワールドギミックとのマーカー干渉）、およびエディタ内グリーンスクリーン修正の新方式を取り込みました。

## [0.2.0-beta.7] - 2026-07-11
### Added / 追加
- Online documentation site published at https://spsndmf.nrzk.net (`documentationUrl`).

  オンラインドキュメントサイト https://spsndmf.nrzk.net を公開（`documentationUrl`）。
### Changed / 変更
- `changelogUrl` now links to the online changelog on the documentation site.

  `changelogUrl` をドキュメントサイト上のオンライン更新履歴に変更。

## [0.2.0-beta.6] - 2026-07-11
### Added / 追加
- Bundled changelog: a bilingual (English / Japanese) `CHANGELOG.md` is now shipped with the package and linked from `changelogUrl`.

  同梱CHANGELOG: 日英併記の `CHANGELOG.md` をパッケージに同梱し、`changelogUrl` からリンク。
### Fixed / 修正
- `licensesUrl` now points to the actual repository (was a dead link).

  `licensesUrl` を実在するリポジトリへ修正（従来はリンク切れ）。

## [0.2.0-beta.5] - 2026-07-11
### Changed / 変更
- Merged upstream VRCFury 1.1360.0 (SPS2 compile / runtime performance improvements).

  上流 VRCFury 1.1360.0 を取り込み（SPS2 のコンパイル・実行時パフォーマンス改善）。
### Added / 追加
- SPS: support for additional Shader Graph shaders, plus `Unlit/Color` and `VRChat/Mobile/Particles/Additive`.

  SPS: 一部の Shader Graph シェーダー、および `Unlit/Color`・`VRChat/Mobile/Particles/Additive` に対応。
- SPS2: depth pass is now disabled by default for plugs (shadows are kept).

  SPS2: プラグの depth パスを既定で無効化（シャドウは維持）。
### Fixed / 修正
- SPS: compatibility with simple shaders that lack a newline before the program block, and improved hilted detection.

  SPS: program ブロック前に改行のない単純なシェーダーへの互換性、および hilted 検出を改善。
- SPS: fixed the bounding box for SPS meshes that are not parented to an avatar.

  SPS: アバター直下にない SPS メッシュのバウンディングボックスを修正。
- SPS: failed shaders are no longer rendered in the editor on macOS.

  SPS: macOS のエディタで失敗したシェーダーを描画しないよう修正。
- SPS: fixed the legacy option not being synced, and a world-editor issue.

  SPS: legacy オプションが同期されない問題とワールドエディタの不具合を修正。

## [0.2.0-beta.3] - 2026-07-07
### Changed / 変更
- Merged upstream VRCFury 1.1351.0, which introduces **SPS2**.

  上流 VRCFury 1.1351.0 を取り込み。**SPS2** を導入。
### Added / 追加
- SPS: additional socket positions (chest / hands / feet), a global-tag toggle on plugs, and an SPS tag override action.

  SPS: ソケット位置の追加（胸・両手・両足）、プラグの global タグ切り替え、SPS タグ上書きアクションを追加。
### Fixed / 修正
- SPS: automatically patch the PCSS shader bug when the shader is used by SPS.

  SPS: PCSS シェーダーが SPS で使われた際のバグを自動パッチ。
- SPS: various path-stop and hole-mesh fixes.

  SPS: path stop とホールメッシュ周りの各種修正。
### Internal / 内部
- `SpsSceneViewRestoreHook` now runs only when SPS content is present on the avatar.

  `SpsSceneViewRestoreHook` を、アバターに SPS コンテンツがある場合のみ動作するよう限定。

## [0.1.0-beta.3] - 2026-07-07
### Changed / 変更
- Merged upstream VRCFury 1.1348.0 (last SPS1 release).

  上流 VRCFury 1.1348.0 を取り込み（SPS1 系の最終リリース）。
### Fixed / 修正
- Ship the missing `.meta` files for the bundled `Editor-Avatars/Plugin` sources.

  同梱する `Editor-Avatars/Plugin` ソースの欠落していた `.meta` を出荷物に含めるよう修正。
- Re-import the patched SPS shader when an outer AssetEditing scope defers it.

  外側の AssetEditing スコープにより延期された場合でも、パッチ済み SPS シェーダーを再インポートするよう修正。
### Internal / 内部
- Normalize folder `.meta` files to Unity's canonical format, and exclude the upstream `UdonApi/` directory from the package.

  フォルダ `.meta` を Unity 標準形式に正規化し、上流の `UdonApi/` ディレクトリをパッケージから除外。

## [0.0.1-beta.2] - 2026-04-26
### Changed / 変更
- Rewrite the `Tools/` and `GameObject/` menu paths during the release transform.

  リリーストランスフォーム時に `Tools/`・`GameObject/` のメニューパスを書き換え。

## [0.0.1-beta.1] - 2026-04-26
### Removed / 削除
- Strip unrelated VRCFury editor menu items (duplicate PhysBone detector, unused-override / test-copy / unused-bone-cleaner / Zawoo deleter) so only SPS ships.

  SPS のみを出荷するため、無関係な VRCFury エディタメニュー（PhysBone 重複検出・不要オーバーライド削除・テストコピー・不要ボーン削除・Zawoo 削除）を除去。
- Neutralize side-effecting init methods (`WhitelistPatch.Init`, `BadInstallDetector.Init`).

  副作用のある初期化（`WhitelistPatch.Init`・`BadInstallDetector.Init`）を無効化。

## [0.0.1-beta.0] - 2026-04-19
### Added / 追加
- Initial release. SPS (Super Plug Shader) extracted from VRCFury and repackaged as an NDMF plugin that cooperates with Modular Avatar.

  初回リリース。VRCFury から SPS（Super Plug Shader）を抽出し、Modular Avatar と協調する NDMF プラグインとして再パッケージ。
