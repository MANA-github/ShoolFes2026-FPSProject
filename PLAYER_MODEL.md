# プレイヤーモデル

`Assets/Models/Avatar.fbx` を自分と同期相手の共通モデルとして使用します。
ゲーム開始時にプレイヤーの子として `AvatarVisual` を生成します。
既存の高さ2m・半径0.5mの当たり判定を保ち、モデルの高さと足元を合わせます。
自分のモデルは影だけを表示し、一人称カメラを頭や胴体が遮らないようにします。
相手のモデルは全身を表示します。

設定は `Assets/Resources/PlayerModelSettings.asset` です。
`Model` にFBX、`Height` に表示上の身長、`Yaw Offset` に正面方向の補正角度を設定できます。
Heightの既定値は2です。これを変えてもサーバーの当たり判定は変わりません。
FBXを別のものに置き換えて参照が外れた場合は、Modelへ再度割り当ててください。

現在のAvatar.fbxにはテクスチャ画像の参照だけがあり、画像データは同梱されていません。
アニメーションクリップもありません。そのため現在は白いTポーズ表示です。
マテリアルやFBXそのものは変更していません。

## Mayaからテクスチャ付きでFBXを出力

1. Mayaで元シーンを開き、テクスチャ画像が正常に読み込まれているか確認します。
   画像ファイル自体がない場合、書き出し設定だけでは元の絵柄を復元できません。
   元データの提供者から画像または画像埋め込み済みのFBXを入手してください。
2. モデルと必要な骨を選択し、`File > Export Selection`（ファイル > 選択項目を書き出し）を開きます。
3. ファイル形式を `FBX export` にします。
4. FBX書き出しオプションの `Embed Media`（メディアを埋め込む）をオンにします。
   ファイル形式は `Binary` を使用して書き出します。
5. UnityにFBXを取り込み、Inspectorの `Materials` タブから `Extract Textures` で画像を抽出します。
   必要なら `Extract Materials` も行い、マテリアルのテクスチャ割り当てを確認します。

Embed Mediaは「既に存在する画像をFBXへ同梱する」設定です。
今回の画像欠落を埋める機能ではありません。

- [Autodesk: FBX Export options](https://help.autodesk.com/cloudhelp/2023/ENU/Maya-DataExchange/files/GUID-FE8DBEAA-C2DD-43B3-9933-4BA4CDDEAA89.htm)
- [Unity 2022.3: Materialsタブ](https://docs.unity3d.com/ja/2022.3/Manual/FBXImporter-Materials.html)
