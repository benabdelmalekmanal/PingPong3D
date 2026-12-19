# PingPong3D | PLAYROOM

Unity 6000.6.6f1, Windows x64. This source edition requires separately authorized assets. Read THIRD_PARTY_NOTICES.md first.

## Assemble before opening Unity

1. Obtain a lawfully held copy of the matching Unity assets from your own licensed project or an authorized provider. Review authorized-files.json for every relative path and SHA-256, including Unity metadata. For Mixamo, obtain rights via Adobe. Obtain matching table models, textures and imagery from their rights holders. Import TextMesh Pro Essentials from the matching Unity installation. Generic downloads alone may have different GUIDs or import settings. No public source for the exact full set is established.
2. From this source folder run the following in PowerShell with Python 3.12. Replace both example directories. The first must contain Assets. Use a new private destination outside both inputs.

    python -B assemble.py "D:\LicensedProject" "D:\PrivatePlayroom"

3. The installer checks every required file before copying and stops on a missing or different file. Hashes check identity only. Never use a public folder as destination. Keep the source checkout closed in Unity.
4. Open the assembled destination in Unity Hub. Allow Package Manager to restore dependencies. Open Assets/PingPongScene.unity and press Play. For Windows builds select this scene alone and keep THIRD_PARTY_NOTICES.md beside the executable. Do not publish the assembled project or executable without separate licensing review.

## Controls

Choose computer or two-player mode, enter names and start the countdown. Blue uses W/S and red uses Up/Down. Space serves on your turn. Escape pauses. First to 11 with a two-point lead wins. The audio panel controls music and effects.

## Publication and history

This academic snapshot excludes restricted raw assets and Oculus/Wit.ai samples. A fresh clone requires the authorized files described above before it can run. Earlier commits still contain imported assets with unresolved redistribution rights and sample client tokens of unverified ownership and validity. Removing them from the current tree does not erase them from history. Do not reuse those tokens or redistribute historical assets without permission.
