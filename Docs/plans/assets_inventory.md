# Assets ready for Phase C (all free; keep the licence file next to the assets)
Container folder /home/claude/assets/Quaternius (CC0, quaternius.com, License.txt in each folder; copy to Assets/_Project/Art/Quaternius/<Pack>):
- EasyEnemy/Spider.fbx: animated (Spider_Attack, Death, Idle, Jump, Walk), 2 materials. Generic rig. PublicTransport has no own licence file: its page says CC0; write a short License.txt saying so with the URL.
- ModularMen: Suit, Swat, Casual, Casual2, Punk. ModularWomen: Formal (long-ish dress), Casual, Soldier. Rigged "Humanoid Rig" exports in T-pose, NO animations (use our Mixamo humanoid clips via Unity Humanoid retargeting). No textures: named flat materials (Skin, Hair, Suit, Tie, White, Black, Eye, Eyebrows, Swat, Visor, LimeGreen, ...) so recolouring is easy: bride = Formal in white + veil, clown = Punk/Suit recoloured (white skin, red hair, bright suit, red nose), soldiers = Swat/Soldier in olive.
- PublicTransport: Bus.fbx (4.1x1.7x1.6 units), TrafficLight.fbx, Bicycle.fbx (separate BackWheel, Frame, FrontWheel, Handle, Saddle).
On Jacob's computer, $HOME/mnt/Downloads (read-only mount in device_bash), Kenney zips (CC0, contain License.txt), unzip only the needed FBX + texture/License into Assets/_Project/Art/Kenney/<Pack>:
- kenney_car-kit.zip: sedan, sedan-sports, suv, suv-luxury, hatchback-sports, taxi, van, truck, delivery, police, ambulance, firetruck, cone, box, debris-*, wheel-*
- kenney_furniture-kit.zip: full furniture set (tables, tableCloth, chairs, kitchenBar, stoolBar, loungeSofa*, bed*, bookcase*, kitchen*, bathroom*, television*, stairs, doorway*, lamps, rugs, plants, radio, speaker, desk, computerScreen, laptop...)
- kenney_nature-kit.zip: trees, bushes, flowers, fences, tents, campfire, rocks...
- kenney_racing-kit.zip: tents, grandstands, barriers, roads, pitsGarage, ramps, light posts
- kenney_city-kit-commercial_2.1.zip, kenney_city-kit-suburban_20.zip: buildings, houses, fences, paths, driveways
Missing (build from primitives): motorbike, manhole, sushi tray, wedding cake, ring, baseball glove, bottle, photo frame, chuppah, sandbags, duffel bags.
Mixamo clips we have: Idle, Walking, Running, Jump, SittingIdle, Waving. More (Crawling, headache, driving, death) only if Jacob signs in to Mixamo in Chrome; otherwise pose by IK/procedural code or author the clip with Blender (python `bpy` is installed in the container and can export FBX).

UPDATE: Mixamo clips now downloaded (made on the Kid_Timmy/Ch09 skeleton, without skin, 30 fps) in $HOME/mnt/Downloads: Crawling.fbx (In Place, loop: baby night 1), Agony.fbx (hands to head: end-of-night pain, B2), "Falling Down.fbx" (death, B1), Driving.fbx (sitting at the wheel, night 7 / possible base for bike), Drinking.fbx (shadow at the bar raising a glass, bar vignette), Salute.fbx (soldiers), Dancing.fbx and Clapping.fbx (wedding guests). Ignore "Salute (1).fbx".
Import them like the other Anim FBXs (avatar: Copy From Other = Kid_Timmy, as in A6). Copy to Assets/_Project/Art/Mixamo/Anim with names without spaces (FallingDown.fbx).
These replace the IK/procedural fallbacks in plan_AB (B1, B2) and plan_C (crawl) where they look good. Bike pose still needs IK.
