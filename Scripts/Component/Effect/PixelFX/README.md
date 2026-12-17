# PixelFX 粒子预制体

框架收录了 [pixelfx-godot 的 244 个效果](https://github.com/winkidney/pixelfx-godot/tree/88eeaaf3033987843265eb81f6061510c0dd664d/src/fx)，分为 21 类，其中 108 个循环播放、136 个单次播放。

## 使用预制体

- 直接实例化 [ParticleSystem](../../../../Prefabs/Effect/ParticleSystem/) 下的预制体。文件和根节点同名。小型爆炸和水花沿用了手动播放设置，其余效果默认自动播放。统一重播时先对根粒子调用 `Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear)`，再调用 `Play(true)`。
- 预制体只使用 Unity 原生粒子系统。需要复用实例时，由调用方管理对象池和回收时机。
- 使用 XY 平面，每世界单位 100 个原始像素。招式按原时序播放，蓄力期间可能有短暂空帧。弹道采用原始发射点或弹头为锚点。转场以左上角为原点，覆盖 3.2 × 1.8 世界单位，需要按相机视口缩放。
- 在 [材质目录](../../../../Materials/PixelFX/) 中按效果名查找。只更换当前效果的主贴图时，在对应材质上指定新图并保留原网格。更改网格时同步调整粒子系统的 Texture Sheet Animation 模块。原图见 [贴图目录](../../../../Textures/Effects/PixelFX/)。
- 主体和辉光使用普通序列帧，部分长动画分段，后缀数字表示接续顺序。飞散粒子和天气发射器使用原生模块。需要角色轮廓的效果以水晶为示例，UI 数字和文字为固定图形。

## 贴图与换图

- 原先贴图合计超过 8 MiB 的 39 个效果中，98 张序列图使用 Standalone 平台的高质量 BC7。其他平台沿用默认导入设置。全部保持 Point 采样，关闭 Mipmap 和 Read/Write。BC7 有损，细线和发光边缘可能有少量色差。
- 其中 13 个效果的 19 个序列层合并了连续相同的帧。换图时沿用当前网格、每格透明留边和 Frame over Time 曲线，按从左到右、从上到下的顺序排帧。多余的尾格留空。换成等时长的新动画时，按有效帧数重新设置曲线。
- 按桌面端导入格式和尺寸统计，这 39 个效果的贴图合计从 422.63 MiB 降至 103.29 MiB。单个预制体只引用自身目录的贴图。实际运行占用取决于已加载的依赖、场景和缓存。

## 分类索引

| 分类 | 数量 | 循环 | 单次 |
| --- | ---: | ---: | ---: |
| [招式](#招式) | 12 | 0 | 12 |
| [火焰](#火焰) | 12 | 9 | 3 |
| [爆炸](#爆炸) | 12 | 0 | 12 |
| [水流](#水流) | 12 | 9 | 3 |
| [冰霜](#冰霜) | 10 | 4 | 6 |
| [雷电](#雷电) | 11 | 6 | 5 |
| [科幻](#科幻) | 12 | 9 | 3 |
| [近战](#近战) | 12 | 0 | 12 |
| [命中](#命中) | 11 | 0 | 11 |
| [弹道](#弹道) | 13 | 7 | 6 |
| [出生与死亡](#出生与死亡) | 10 | 0 | 10 |
| [奥术](#奥术) | 12 | 5 | 7 |
| [神圣](#神圣) | 10 | 4 | 6 |
| [暗影](#暗影) | 12 | 6 | 6 |
| [状态](#状态) | 13 | 12 | 1 |
| [自然](#自然) | 13 | 4 | 9 |
| [天气](#天气) | 12 | 12 | 0 |
| [界面](#界面) | 12 | 0 | 12 |
| [拾取](#拾取) | 11 | 9 | 2 |
| [转场](#转场) | 10 | 0 | 10 |
| [小生物](#小生物) | 12 | 12 | 0 |

## 原版模块与预制体

源路径相对于原项目的 `src/fx/`，省略 `.js`。许可及署名见 [PixelFX-LICENSE.txt](PixelFX-LICENSE.txt)。

### 招式

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 张弓射箭 | 单次 | `moves/arrow-shot` | [Effect_ArrowShot_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_ArrowShot_PixelFX.prefab) |
| 突进斩 | 单次 | `moves/dash-strike` | [Effect_DashStrike_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_DashStrike_PixelFX.prefab) |
| 震地践踏 | 单次 | `moves/earth-stomp` | [Effect_EarthStomp_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_EarthStomp_PixelFX.prefab) |
| 投掷火球 | 单次 | `moves/fireball-throw` | [Effect_FireballThrow_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_FireballThrow_PixelFX.prefab) |
| 跃起砸地 | 单次 | `moves/ground-pound` | [Effect_GroundPound_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_GroundPound_PixelFX.prefab) |
| 神圣惩击 | 单次 | `moves/holy-smite` | [Effect_HolySmite_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_HolySmite_PixelFX.prefab) |
| 投掷冰枪 | 单次 | `moves/ice-lance-throw` | [Effect_IceLanceThrow_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_IceLanceThrow_PixelFX.prefab) |
| 召唤雷电 | 单次 | `moves/lightning-call` | [Effect_LightningCall_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_LightningCall_PixelFX.prefab) |
| 召唤陨石 | 单次 | `moves/meteor-call` | [Effect_MeteorCall_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_MeteorCall_PixelFX.prefab) |
| 手枪三连射 | 单次 | `moves/pistol-shots` | [Effect_PistolShots_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_PistolShots_PixelFX.prefab) |
| 火箭筒发射 | 单次 | `moves/rocket-launcher` | [Effect_RocketLauncher_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_RocketLauncher_PixelFX.prefab) |
| 剑术连击 | 单次 | `moves/sword-combo` | [Effect_SwordCombo_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Moves/Effect_SwordCombo_PixelFX.prefab) |

### 火焰

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 火盆 | 循环 | `fire/brazier` | [Effect_Brazier_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Brazier_PixelFX.prefab) |
| 篝火 | 循环 | `fire/campfire` | [Effect_Campfire_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Campfire_PixelFX.prefab) |
| 蜡烛 | 循环 | `fire/candle` | [Effect_Candle_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Candle_PixelFX.prefab) |
| 火焰吐息 | 循环 | `fire/fire-breath` | [Effect_FireBreath_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_FireBreath_PixelFX.prefab) |
| 火焰之环 | 单次 | `fire/fire-ring` | [Effect_FireRing_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_FireRing_PixelFX.prefab) |
| 火焰龙卷 | 循环 | `fire/fire-tornado` | [Effect_FireTornado_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_FireTornado_PixelFX.prefab) |
| 火球 | 循环 | `fire/fireball` | [Effect_Fireball_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Fireball_PixelFX.prefab) |
| 烈焰之柱 | 单次 | `fire/flame-pillar` | [Effect_FlamePillar_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_FlamePillar_PixelFX.prefab) |
| 火焰喷射器 | 循环 | `fire/flamethrower` | [Effect_Flamethrower_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Flamethrower_PixelFX.prefab) |
| 陨石坠落 | 单次 | `fire/meteor` | [Effect_Meteor_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Meteor_PixelFX.prefab) |
| 灵火 | 循环 | `fire/spirit-flame` | [Effect_SpiritFlame_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_SpiritFlame_PixelFX.prefab) |
| 火炬 | 循环 | `fire/torch` | [Effect_Torch_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Fire/Effect_Torch_PixelFX.prefab) |

### 爆炸

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 火药桶爆炸 | 单次 | `explosions/barrel-explosion` | [Effect_BarrelExplosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_BarrelExplosion_PixelFX.prefab) |
| 大型爆炸 | 单次 | `explosions/big-explosion` | [Effect_BigExplosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_BigExplosion_PixelFX.prefab) |
| 漫画爆字 | 单次 | `explosions/cartoon-pow` | [Effect_CartoonPow_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_CartoonPow_PixelFX.prefab) |
| 泥土爆破 | 单次 | `explosions/dirt-explosion` | [Effect_DirtExplosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_DirtExplosion_PixelFX.prefab) |
| 烟花绽放 | 单次 | `explosions/firework-burst` | [Effect_FireworkBurst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Firework/Effect_FireworkBurst_PixelFX.prefab) |
| 火箭烟花 | 单次 | `explosions/firework-rocket` | [Effect_FireworkRocket_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Firework/Effect_FireworkRocket_PixelFX.prefab) |
| 手榴弹 | 单次 | `explosions/grenade` | [Effect_Grenade_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_Grenade_PixelFX.prefab) |
| 内爆 | 单次 | `explosions/implosion` | [Effect_Implosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_Implosion_PixelFX.prefab) |
| 核爆 | 单次 | `explosions/nuke` | [Effect_Nuke_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_Nuke_PixelFX.prefab) |
| 等离子爆炸 | 单次 | `explosions/plasma-explosion` | [Effect_PlasmaExplosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_PlasmaExplosion_PixelFX.prefab) |
| 小型爆炸 | 单次 | `explosions/small-explosion` | [Effect_SmallExplosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_SmallExplosion_PixelFX.prefab) |
| 烟雾弹 | 单次 | `explosions/smoke-bomb` | [Effect_SmokeBomb_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Burst/Effect_SmokeBomb_PixelFX.prefab) |

### 水流

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 气泡 | 循环 | `water/bubbles` | [Effect_Bubbles_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Bubbles_PixelFX.prefab) |
| 滴水 | 循环 | `water/drip` | [Effect_Drip_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Drip_PixelFX.prefab) |
| 喷泉 | 循环 | `water/fountain` | [Effect_Fountain_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Fountain_PixelFX.prefab) |
| 间歇泉 | 单次 | `water/geyser` | [Effect_Geyser_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Geyser_PixelFX.prefab) |
| 雨滴飞溅 | 循环 | `water/rain-splash` | [Effect_RainSplash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_RainSplash_PixelFX.prefab) |
| 涟漪 | 循环 | `water/ripples` | [Effect_Ripples_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Ripples_PixelFX.prefab) |
| 水花 | 单次 | `water/splash` | [Effect_Splash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Splash_PixelFX.prefab) |
| 高压水柱 | 循环 | `water/water-jet` | [Effect_WaterJet_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_WaterJet_PixelFX.prefab) |
| 水球 | 循环 | `water/water-orb` | [Effect_WaterOrb_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_WaterOrb_PixelFX.prefab) |
| 瀑布 | 循环 | `water/waterfall` | [Effect_Waterfall_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Waterfall_PixelFX.prefab) |
| 浪花拍岸 | 单次 | `water/wave-crash` | [Effect_WaveCrash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_WaveCrash_PixelFX.prefab) |
| 漩涡 | 循环 | `water/whirlpool` | [Effect_Whirlpool_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Water/Effect_Whirlpool_PixelFX.prefab) |

### 冰霜

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 冰雪漩涡 | 循环 | `ice/blizzard-vortex` | [Effect_BlizzardVortex_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_BlizzardVortex_PixelFX.prefab) |
| 冰封 | 单次 | `ice/freeze` | [Effect_Freeze_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_Freeze_PixelFX.prefab) |
| 寒霜吐息 | 循环 | `ice/frost-breath` | [Effect_FrostBreath_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_FrostBreath_PixelFX.prefab) |
| 冰霜新星 | 单次 | `ice/frost-nova` | [Effect_FrostNova_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_FrostNova_PixelFX.prefab) |
| 冰晶 | 循环 | `ice/ice-crystal` | [Effect_IceCrystal_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_IceCrystal_PixelFX.prefab) |
| 冰枪 | 循环 | `ice/ice-lance` | [Effect_IceLance_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_IceLance_PixelFX.prefab) |
| 冰块碎裂 | 单次 | `ice/ice-shatter` | [Effect_IceShatter_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_IceShatter_PixelFX.prefab) |
| 冰刺 | 单次 | `ice/ice-spikes` | [Effect_IceSpikes_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_IceSpikes_PixelFX.prefab) |
| 冰锥坠落 | 单次 | `ice/icicle-fall` | [Effect_IcicleFall_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_IcicleFall_PixelFX.prefab) |
| 雪花迸发 | 单次 | `ice/snowflake-burst` | [Effect_SnowflakeBurst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Ice/Effect_SnowflakeBurst_PixelFX.prefab) |

### 雷电

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 球状闪电 | 循环 | `lightning/ball-lightning` | [Effect_BallLightning_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_BallLightning_PixelFX.prefab) |
| 连锁闪电 | 单次 | `lightning/chain-lightning` | [Effect_ChainLightning_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_ChainLightning_PixelFX.prefab) |
| 电能蓄力 | 单次 | `lightning/charge-up` | [Effect_ChargeUp_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_ChargeUp_PixelFX.prefab) |
| 触电 | 循环 | `lightning/electrified` | [Effect_Electrified_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_Electrified_PixelFX.prefab) |
| 落雷 | 单次 | `lightning/lightning-strike` | [Effect_LightningStrike_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_LightningStrike_PixelFX.prefab) |
| 等离子球 | 循环 | `lightning/plasma-ball` | [Effect_PlasmaBall_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_PlasmaBall_PixelFX.prefab) |
| 电弧 | 循环 | `lightning/spark-arc` | [Effect_SparkArc_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_SparkArc_PixelFX.prefab) |
| 雷云 | 循环 | `lightning/storm-cloud` | [Effect_StormCloud_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_StormCloud_PixelFX.prefab) |
| 特斯拉线圈 | 循环 | `lightning/tesla-coil` | [Effect_TeslaCoil_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_TeslaCoil_PixelFX.prefab) |
| 霹雳 | 单次 | `lightning/thunderclap` | [Effect_Thunderclap_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_Thunderclap_PixelFX.prefab) |
| 电击命中 | 单次 | `lightning/zap-hit` | [Effect_ZapHit_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Lightning/Effect_ZapHit_PixelFX.prefab) |

### 科幻

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 电磁脉冲 | 单次 | `scifi/emp-blast` | [Effect_EmpBlast_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_EmpBlast_PixelFX.prefab) |
| 能量核心 | 循环 | `scifi/energy-core` | [Effect_EnergyCore_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_EnergyCore_PixelFX.prefab) |
| 防护力场 | 循环 | `scifi/force-field` | [Effect_ForceField_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_ForceField_PixelFX.prefab) |
| 信号故障 | 循环 | `scifi/glitch` | [Effect_Glitch_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_Glitch_PixelFX.prefab) |
| 全息投影 | 循环 | `scifi/hologram` | [Effect_Hologram_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_Hologram_PixelFX.prefab) |
| 喷气背包 | 循环 | `scifi/jetpack` | [Effect_Jetpack_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_Jetpack_PixelFX.prefab) |
| 激光网 | 循环 | `scifi/laser-grid` | [Effect_LaserGrid_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_LaserGrid_PixelFX.prefab) |
| 扫描仪 | 循环 | `scifi/scanner` | [Effect_Scanner_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_Scanner_PixelFX.prefab) |
| 传送台 | 循环 | `scifi/teleporter-pad` | [Effect_TeleporterPad_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_TeleporterPad_PixelFX.prefab) |
| 牵引光束 | 循环 | `scifi/tractor-beam` | [Effect_TractorBeam_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_TractorBeam_PixelFX.prefab) |
| 跃迁进入 | 单次 | `scifi/warp-in` | [Effect_WarpIn_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_WarpIn_PixelFX.prefab) |
| 跃迁离开 | 单次 | `scifi/warp-out` | [Effect_WarpOut_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/SciFi/Effect_WarpOut_PixelFX.prefab) |

### 近战

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 利爪横扫 | 单次 | `melee/claw-swipe` | [Effect_ClawSwipe_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_ClawSwipe_PixelFX.prefab) |
| 匕首连斩 | 单次 | `melee/dagger-flurry` | [Effect_DaggerFlurry_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_DaggerFlurry_PixelFX.prefab) |
| 交叉双斩 | 单次 | `melee/double-slash` | [Effect_DoubleSlash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_DoubleSlash_PixelFX.prefab) |
| 重锤猛击 | 单次 | `melee/hammer-smash` | [Effect_HammerSmash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_HammerSmash_PixelFX.prefab) |
| 强力劈砍 | 单次 | `melee/heavy-cleave` | [Effect_HeavyCleave_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_HeavyCleave_PixelFX.prefab) |
| 镰刀收割 | 单次 | `melee/scythe-reap` | [Effect_ScytheReap_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_ScytheReap_PixelFX.prefab) |
| 长矛横扫 | 单次 | `melee/spear-sweep` | [Effect_SpearSweep_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_SpearSweep_PixelFX.prefab) |
| 回旋斩 | 单次 | `melee/spin-slash` | [Effect_SpinSlash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_SpinSlash_PixelFX.prefab) |
| 剑斩 | 单次 | `melee/sword-slash` | [Effect_SwordSlash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_SwordSlash_PixelFX.prefab) |
| 突刺 | 单次 | `melee/thrust` | [Effect_Thrust_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_Thrust_PixelFX.prefab) |
| 上勾拳 | 单次 | `melee/uppercut` | [Effect_Uppercut_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_Uppercut_PixelFX.prefab) |
| 甩鞭 | 单次 | `melee/whip-crack` | [Effect_WhipCrack_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Slash/Effect_WhipCrack_PixelFX.prefab) |

### 命中

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 钝击 | 单次 | `impacts/blunt-hit` | [Effect_BluntHit_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_BluntHit_PixelFX.prefab) |
| 子弹命中 | 单次 | `impacts/bullet-impact` | [Effect_BulletImpact_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_BulletImpact_PixelFX.prefab) |
| 暴击 | 单次 | `impacts/crit-hit` | [Effect_CritHit_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_CritHit_PixelFX.prefab) |
| 砸地冲击 | 单次 | `impacts/ground-slam` | [Effect_GroundSlam_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_GroundSlam_PixelFX.prefab) |
| 重重落地 | 单次 | `impacts/heavy-landing` | [Effect_HeavyLanding_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_HeavyLanding_PixelFX.prefab) |
| 受击闪白 | 单次 | `impacts/hit-flash` | [Effect_HitFlash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_HitFlash_PixelFX.prefab) |
| 命中火花 | 单次 | `impacts/hit-spark` | [Effect_HitSpark_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_HitSpark_PixelFX.prefab) |
| 冲击帧 | 单次 | `impacts/impact-frame` | [Effect_ImpactFrame_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_ImpactFrame_PixelFX.prefab) |
| 招架 | 单次 | `impacts/parry` | [Effect_Parry_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_Parry_PixelFX.prefab) |
| 跳弹 | 单次 | `impacts/ricochet` | [Effect_Ricochet_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Hit/Effect_Ricochet_PixelFX.prefab) |
| 护盾格挡 | 单次 | `impacts/shield-block` | [Effect_ShieldBlock_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shield/Effect_ShieldBlock_PixelFX.prefab) |

### 弹道

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 飞箭 | 循环 | `projectiles/arrow` | [Effect_Arrow_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_Arrow_PixelFX.prefab) |
| 曳光弹 | 循环 | `projectiles/bullet-tracer` | [Effect_BulletTracer_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_BulletTracer_PixelFX.prefab) |
| 火炮发射 | 单次 | `projectiles/cannonball` | [Effect_Cannonball_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_Cannonball_PixelFX.prefab) |
| 能量飞盘 | 循环 | `projectiles/energy-disc` | [Effect_EnergyDisc_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_EnergyDisc_PixelFX.prefab) |
| 信号弹 | 单次 | `projectiles/flare` | [Effect_Flare_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_Flare_PixelFX.prefab) |
| 追踪导弹 | 单次 | `projectiles/homing-missile` | [Effect_HomingMissile_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_HomingMissile_PixelFX.prefab) |
| 激光弹 | 循环 | `projectiles/laser-bolt` | [Effect_LaserBolt_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_LaserBolt_PixelFX.prefab) |
| 魔法飞弹 | 单次 | `projectiles/magic-missile` | [Effect_MagicMissile_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_MagicMissile_PixelFX.prefab) |
| 手枪射击 | 单次 | `projectiles/muzzle-pistol` | [Effect_MuzzlePistol_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_MuzzlePistol_PixelFX.prefab) |
| 霰弹枪开火 | 单次 | `projectiles/muzzle-shotgun` | [Effect_MuzzleShotgun_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_MuzzleShotgun_PixelFX.prefab) |
| 冲锋枪连射 | 循环 | `projectiles/muzzle-smg` | [Effect_MuzzleSmg_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_MuzzleSmg_PixelFX.prefab) |
| 等离子弹 | 循环 | `projectiles/plasma-shot` | [Effect_PlasmaShot_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_PlasmaShot_PixelFX.prefab) |
| 火箭弹 | 循环 | `projectiles/rocket` | [Effect_Rocket_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Combat/Bullet/Effect_Rocket_PixelFX.prefab) |

### 出生与死亡

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 金币掉落 | 单次 | `spawn/coin-drop` | [Effect_CoinDrop_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_CoinDrop_PixelFX.prefab) |
| 粒子解体 | 单次 | `spawn/disintegrate` | [Effect_Disintegrate_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_Disintegrate_PixelFX.prefab) |
| 焚烧消散 | 单次 | `spawn/dissolve-burn` | [Effect_DissolveBurn_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_DissolveBurn_PixelFX.prefab) |
| 破壳孵化 | 单次 | `spawn/egg-hatch` | [Effect_EggHatch_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_EggHatch_PixelFX.prefab) |
| 烟团消散 | 单次 | `spawn/poof` | [Effect_Poof_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_Poof_PixelFX.prefab) |
| 重生光柱 | 单次 | `spawn/respawn-beam` | [Effect_RespawnBeam_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_RespawnBeam_PixelFX.prefab) |
| 冰封碎裂 | 单次 | `spawn/shatter-death` | [Effect_ShatterDeath_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_ShatterDeath_PixelFX.prefab) |
| 灵魂升空 | 单次 | `spawn/soul-rise` | [Effect_SoulRise_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_SoulRise_PixelFX.prefab) |
| 召唤传送门 | 单次 | `spawn/spawn-portal` | [Effect_SpawnPortal_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_SpawnPortal_PixelFX.prefab) |
| 破土召唤 | 单次 | `spawn/summon-rise` | [Effect_SummonRise_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Spawn/Effect_SummonRise_PixelFX.prefab) |

### 奥术

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 奥术射线 | 循环 | `arcane/arcane-beam` | [Effect_ArcaneBeam_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_ArcaneBeam_PixelFX.prefab) |
| 奥术飞弹 | 单次 | `arcane/arcane-missiles` | [Effect_ArcaneMissiles_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_ArcaneMissiles_PixelFX.prefab) |
| 奥术宝珠 | 循环 | `arcane/arcane-orb` | [Effect_ArcaneOrb_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_ArcaneOrb_PixelFX.prefab) |
| 法术蓄力 | 循环 | `arcane/spell-charge` | [Effect_SpellCharge_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_SpellCharge_PixelFX.prefab) |
| 法力迸发 | 单次 | `arcane/mana-burst` | [Effect_ManaBurst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_ManaBurst_PixelFX.prefab) |
| 星落 | 单次 | `arcane/star-fall` | [Effect_StarFall_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_StarFall_PixelFX.prefab) |
| 符文法阵 | 循环 | `arcane/rune-circle` | [Effect_RuneCircle_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_RuneCircle_PixelFX.prefab) |
| 法阵施放 | 单次 | `arcane/magic-circle-cast` | [Effect_MagicCircleCast_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_MagicCircleCast_PixelFX.prefab) |
| 传送门 | 循环 | `arcane/portal` | [Effect_Portal_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_Portal_PixelFX.prefab) |
| 闪入 | 单次 | `arcane/blink-in` | [Effect_BlinkIn_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_BlinkIn_PixelFX.prefab) |
| 闪出 | 单次 | `arcane/blink-out` | [Effect_BlinkOut_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_BlinkOut_PixelFX.prefab) |
| 时间静止 | 单次 | `arcane/time-stop` | [Effect_TimeStop_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Arcane/Effect_TimeStop_PixelFX.prefab) |

### 神圣

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 祝福 | 循环 | `holy/blessing` | [Effect_Blessing_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_Blessing_PixelFX.prefab) |
| 神圣护盾 | 循环 | `holy/divine-shield` | [Effect_DivineShield_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_DivineShield_PixelFX.prefab) |
| 羽毛飞散 | 单次 | `holy/feather-burst` | [Effect_FeatherBurst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_FeatherBurst_PixelFX.prefab) |
| 光环 | 循环 | `holy/halo` | [Effect_Halo_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_Halo_PixelFX.prefab) |
| 治疗 | 单次 | `holy/heal` | [Effect_Heal_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Buff/Effect_Heal_PixelFX.prefab) |
| 治疗之环 | 单次 | `holy/heal-aoe` | [Effect_HealAoe_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_HealAoe_PixelFX.prefab) |
| 圣光之柱 | 单次 | `holy/holy-pillar` | [Effect_HolyPillar_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_HolyPillar_PixelFX.prefab) |
| 复活 | 单次 | `holy/resurrection` | [Effect_Resurrection_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_Resurrection_PixelFX.prefab) |
| 惩击 | 单次 | `holy/smite` | [Effect_Smite_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_Smite_PixelFX.prefab) |
| 日耀 | 循环 | `holy/sunburst` | [Effect_Sunburst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Holy/Effect_Sunburst_PixelFX.prefab) |

### 暗影

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 黑洞 | 循环 | `shadow/black-hole` | [Effect_BlackHole_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_BlackHole_PixelFX.prefab) |
| 诅咒 | 单次 | `shadow/curse` | [Effect_Curse_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_Curse_PixelFX.prefab) |
| 暗影爆炸 | 单次 | `shadow/dark-explosion` | [Effect_DarkExplosion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_DarkExplosion_PixelFX.prefab) |
| 日食 | 循环 | `shadow/eclipse` | [Effect_Eclipse_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_Eclipse_PixelFX.prefab) |
| 暗影之手 | 单次 | `shadow/grasping-hands` | [Effect_GraspingHands_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_GraspingHands_PixelFX.prefab) |
| 诅咒符印 | 单次 | `shadow/hex-sigil` | [Effect_HexSigil_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_HexSigil_PixelFX.prefab) |
| 生命偷取 | 单次 | `shadow/life-steal` | [Effect_LifeSteal_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_LifeSteal_PixelFX.prefab) |
| 亡灵骷髅 | 循环 | `shadow/necro-skulls` | [Effect_NecroSkulls_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_NecroSkulls_PixelFX.prefab) |
| 暗影烈焰 | 循环 | `shadow/shadow-flames` | [Effect_ShadowFlames_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_ShadowFlames_PixelFX.prefab) |
| 暗影触须 | 单次 | `shadow/shadow-tendrils` | [Effect_ShadowTendrils_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_ShadowTendrils_PixelFX.prefab) |
| 灵魂汲取 | 循环 | `shadow/soul-drain` | [Effect_SoulDrain_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_SoulDrain_PixelFX.prefab) |
| 虚空宝珠 | 循环 | `shadow/void-orb` | [Effect_VoidOrb_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Shadow/Effect_VoidOrb_PixelFX.prefab) |

### 状态

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 流血 | 循环 | `status/bleeding` | [Effect_Bleeding_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Bleeding_PixelFX.prefab) |
| 燃烧 | 循环 | `status/burning` | [Effect_Burning_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Burning_PixelFX.prefab) |
| 魅惑 | 循环 | `status/charmed` | [Effect_Charmed_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Charmed_PixelFX.prefab) |
| 混乱 | 循环 | `status/confused` | [Effect_Confused_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Confused_PixelFX.prefab) |
| 受诅咒 | 循环 | `status/cursed` | [Effect_Cursed_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Cursed_PixelFX.prefab) |
| 冻结 | 循环 | `status/frozen` | [Effect_Frozen_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Frozen_PixelFX.prefab) |
| 加速 | 循环 | `status/haste` | [Effect_Haste_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Haste_PixelFX.prefab) |
| 石化 | 单次 | `status/petrified` | [Effect_Petrified_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Petrified_PixelFX.prefab) |
| 中毒 | 循环 | `status/poisoned` | [Effect_Poisoned_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Poisoned_PixelFX.prefab) |
| 狂怒 | 循环 | `status/rage` | [Effect_Rage_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Rage_PixelFX.prefab) |
| 睡眠 | 循环 | `status/sleep` | [Effect_Sleep_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Sleep_PixelFX.prefab) |
| 减速 | 循环 | `status/slowed` | [Effect_Slowed_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Slowed_PixelFX.prefab) |
| 眩晕 | 循环 | `status/stunned` | [Effect_Stunned_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Status/Effect_Stunned_PixelFX.prefab) |

### 自然

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 酸液飞溅 | 单次 | `nature/acid-splash` | [Effect_AcidSplash_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_AcidSplash_PixelFX.prefab) |
| 巨石 | 单次 | `nature/boulder` | [Effect_Boulder_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_Boulder_PixelFX.prefab) |
| 岩刺 | 单次 | `nature/earth-spike` | [Effect_EarthSpike_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_EarthSpike_PixelFX.prefab) |
| 治愈之花 | 单次 | `nature/healing-bloom` | [Effect_HealingBloom_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_HealingBloom_PixelFX.prefab) |
| 飞叶风暴 | 循环 | `nature/leaf-storm` | [Effect_LeafStorm_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_LeafStorm_PixelFX.prefab) |
| 毒云 | 循环 | `nature/poison-cloud` | [Effect_PoisonCloud_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_PoisonCloud_PixelFX.prefab) |
| 地震 | 单次 | `nature/quake` | [Effect_Quake_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_Quake_PixelFX.prefab) |
| 树根缠绕 | 单次 | `nature/root-snare` | [Effect_RootSnare_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_RootSnare_PixelFX.prefab) |
| 孢子爆发 | 单次 | `nature/spore-burst` | [Effect_SporeBurst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_SporeBurst_PixelFX.prefab) |
| 荆棘 | 单次 | `nature/thorns` | [Effect_Thorns_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_Thorns_PixelFX.prefab) |
| 龙卷风 | 循环 | `nature/tornado` | [Effect_Tornado_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_Tornado_PixelFX.prefab) |
| 毒液池 | 循环 | `nature/toxic-puddle` | [Effect_ToxicPuddle_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_ToxicPuddle_PixelFX.prefab) |
| 藤鞭 | 单次 | `nature/vine-whip` | [Effect_VineWhip_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Nature/Effect_VineWhip_PixelFX.prefab) |

### 天气

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 极光 | 循环 | `weather/aurora` | [Effect_Aurora_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Aurora_PixelFX.prefab) |
| 暴风雪 | 循环 | `weather/blizzard` | [Effect_Blizzard_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Blizzard_PixelFX.prefab) |
| 樱花飘落 | 循环 | `weather/cherry-blossoms` | [Effect_CherryBlossoms_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_CherryBlossoms_PixelFX.prefab) |
| 浮云 | 循环 | `weather/clouds` | [Effect_Clouds_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Clouds_PixelFX.prefab) |
| 落叶 | 循环 | `weather/falling-leaves` | [Effect_FallingLeaves_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_FallingLeaves_PixelFX.prefab) |
| 萤火虫 | 循环 | `weather/fireflies` | [Effect_Fireflies_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Fireflies_PixelFX.prefab) |
| 雾 | 循环 | `weather/fog` | [Effect_Fog_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Fog_PixelFX.prefab) |
| 斜射光束 | 循环 | `weather/god-rays` | [Effect_GodRays_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_GodRays_PixelFX.prefab) |
| 降雨 | 循环 | `weather/rain` | [Effect_Rain_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Rain_PixelFX.prefab) |
| 流星 | 循环 | `weather/shooting-stars` | [Effect_ShootingStars_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_ShootingStars_PixelFX.prefab) |
| 降雪 | 循环 | `weather/snow` | [Effect_Snow_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Snow_PixelFX.prefab) |
| 雷雨 | 循环 | `weather/storm` | [Effect_Storm_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Weather/Effect_Storm_PixelFX.prefab) |

### 界面

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 成就解锁 | 单次 | `ui/achievement` | [Effect_Achievement_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_Achievement_PixelFX.prefab) |
| 金币收集 | 单次 | `ui/coin-collect` | [Effect_CoinCollect_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_CoinCollect_PixelFX.prefab) |
| 连击计数 | 单次 | `ui/combo-counter` | [Effect_ComboCounter_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_ComboCounter_PixelFX.prefab) |
| 彩纸礼花 | 单次 | `ui/confetti` | [Effect_Confetti_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_Confetti_PixelFX.prefab) |
| 倒计时 | 单次 | `ui/countdown` | [Effect_Countdown_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_Countdown_PixelFX.prefab) |
| 暴击数字 | 单次 | `ui/crit-number` | [Effect_CritNumber_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_CritNumber_PixelFX.prefab) |
| 伤害数字 | 单次 | `ui/damage-number` | [Effect_DamageNumber_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_DamageNumber_PixelFX.prefab) |
| 感叹号 | 单次 | `ui/exclamation` | [Effect_Exclamation_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_Exclamation_PixelFX.prefab) |
| 血条受击 | 单次 | `ui/health-bar-hit` | [Effect_HealthBarHit_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_HealthBarHit_PixelFX.prefab) |
| 爱心破碎 | 单次 | `ui/heart-lost` | [Effect_HeartLost_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_HeartLost_PixelFX.prefab) |
| 升级 | 单次 | `ui/level-up` | [Effect_LevelUp_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_LevelUp_PixelFX.prefab) |
| 任务完成 | 单次 | `ui/quest-complete` | [Effect_QuestComplete_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/UI/Effect_QuestComplete_PixelFX.prefab) |

### 拾取

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 开启宝箱 | 单次 | `pickups/chest-open` | [Effect_ChestOpen_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_ChestOpen_PixelFX.prefab) |
| 旋转金币 | 循环 | `pickups/coin-spin` | [Effect_CoinSpin_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Money/Effect_CoinSpin_PixelFX.prefab) |
| 拾取爆发 | 单次 | `pickups/collect-burst` | [Effect_CollectBurst_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_CollectBurst_PixelFX.prefab) |
| 水晶碎片 | 循环 | `pickups/crystal-shard` | [Effect_CrystalShard_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_CrystalShard_PixelFX.prefab) |
| 旋转宝石 | 循环 | `pickups/gem-spin` | [Effect_GemSpin_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_GemSpin_PixelFX.prefab) |
| 生命之心 | 循环 | `pickups/heart-pickup` | [Effect_HeartPickup_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_HeartPickup_PixelFX.prefab) |
| 钥匙闪光 | 循环 | `pickups/key-glint` | [Effect_KeyGlint_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_KeyGlint_PixelFX.prefab) |
| 掉落光柱 | 循环 | `pickups/loot-beam` | [Effect_LootBeam_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_LootBeam_PixelFX.prefab) |
| 药水 | 循环 | `pickups/potion` | [Effect_Potion_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_Potion_PixelFX.prefab) |
| 力量之星 | 循环 | `pickups/power-star` | [Effect_PowerStar_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_PowerStar_PixelFX.prefab) |
| 经验球 | 循环 | `pickups/xp-orb` | [Effect_XpOrb_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Pickup/Effect_XpOrb_PixelFX.prefab) |

### 转场

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 百叶窗 | 单次 | `transitions/blinds` | [Effect_Blinds_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_Blinds_PixelFX.prefab) |
| 燃烧转场 | 单次 | `transitions/burn-away` | [Effect_BurnAway_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_BurnAway_PixelFX.prefab) |
| 电视关机 | 单次 | `transitions/crt-off` | [Effect_CrtOff_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_CrtOff_PixelFX.prefab) |
| 菱形转场 | 单次 | `transitions/diamond-wipe` | [Effect_DiamondWipe_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_DiamondWipe_PixelFX.prefab) |
| 故障转场 | 单次 | `transitions/glitch-wipe` | [Effect_GlitchWipe_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_GlitchWipe_PixelFX.prefab) |
| 圆形开合 | 单次 | `transitions/iris` | [Effect_Iris_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_Iris_PixelFX.prefab) |
| 像素溶解 | 单次 | `transitions/pixel-dissolve` | [Effect_PixelDissolve_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_PixelDissolve_PixelFX.prefab) |
| 玻璃碎裂 | 单次 | `transitions/shatter-wipe` | [Effect_ShatterWipe_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_ShatterWipe_PixelFX.prefab) |
| 斩切转场 | 单次 | `transitions/slash-wipe` | [Effect_SlashWipe_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_SlashWipe_PixelFX.prefab) |
| 星形开合 | 单次 | `transitions/star-iris` | [Effect_StarIris_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Transitions/Effect_StarIris_PixelFX.prefab) |

### 小生物

| 名称 | 播放 | 源路径 | 预制体 |
| --- | --- | --- | --- |
| 蝙蝠 | 循环 | `critters/bat` | [Effect_Bat_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Bat_PixelFX.prefab) |
| 飞鸟 | 循环 | `critters/bird` | [Effect_Bird_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Bird_PixelFX.prefab) |
| 蝴蝶 | 循环 | `critters/butterfly` | [Effect_Butterfly_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Butterfly_PixelFX.prefab) |
| 浮空眼球 | 循环 | `critters/eyeball` | [Effect_Eyeball_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Eyeball_PixelFX.prefab) |
| 鱼群 | 循环 | `critters/fish-school` | [Effect_FishSchool_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_FishSchool_PixelFX.prefab) |
| 飞行骷髅 | 循环 | `critters/flying-skull` | [Effect_FlyingSkull_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_FlyingSkull_PixelFX.prefab) |
| 青蛙 | 循环 | `critters/frog` | [Effect_Frog_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Frog_PixelFX.prefab) |
| 幽灵 | 循环 | `critters/ghost` | [Effect_Ghost_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Ghost_PixelFX.prefab) |
| 水母 | 循环 | `critters/jellyfish` | [Effect_Jellyfish_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Jellyfish_PixelFX.prefab) |
| 史莱姆 | 循环 | `critters/slime` | [Effect_Slime_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Slime_PixelFX.prefab) |
| 蛇 | 循环 | `critters/snake` | [Effect_Snake_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Snake_PixelFX.prefab) |
| 鬼火 | 循环 | `critters/wisp` | [Effect_Wisp_PixelFX.prefab](../../../../Prefabs/Effect/ParticleSystem/Critters/Effect_Wisp_PixelFX.prefab) |
