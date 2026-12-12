-- Wilds Input Manager · Wilds / Ascendance. Direction is sampled by the native start-turn
-- code. No stick synthesis, transform writes, camera changes or simulated L2.
local base="WildsInputManager"
local function load(name)
 local ok,data=pcall(json.load_file,name)
 if ok and type(data)=="table" then return data end
 return {}
end
local cfg=load(base..".json")
local edition=cfg.edition or "Wilds"
if edition~="Wilds" and edition~="Ascendance" then return end
local beta=edition=="Ascendance"
local prefs,learn,enabled={},false,{}
local function editionOK()
 local pad=sdk.find_type_definition("app.PlayerKey.PAD")
 if not pad then return false end
 for _,field in ipairs(pad:get_fields()) do
  if field:is_literal() and field:get_name()=="MAX" then
   return field:get_data(nil)==(beta and 86 or 76)
  end
 end
 return false
end
local ok,matching=pcall(editionOK)
if not ok or not matching then log.warn("[WIM turns] Unknown controller table or wrong edition");return end
local cacheFile=base..".moves.json"
local catalog=load(cacheFile)
if catalog.schema~=1 or (catalog.edition or "Wilds")~=edition or type(catalog.weapons)~="table" then catalog={schema=1,weapons={}} end
catalog.edition=edition
local frame,master,wp,active,dirty=0,nil,nil,nil,false
local guideID,seen=nil,{}
-- Fixed equipment data. Never walk the live action list in a shipping build.
local registry=beta and {
 ["wp00.cWpOn"]={1,0,1,965163840},
 ["wp00.cWpSpOn"]={1,2,2,-981607168},
 ["wp00.cWpMoveSpOn"]={1,3,2,-981607168},
 ["wp00.cWpFlyOn"]={1,4,1,1329235968},
 ["wp00.cWpFlySpOn"]={1,5,1,1696071296},
 ["wp00.cDodge"]={1,19,1,-1048909184},
 ["wp00.cDodgeBack"]={1,21,5,-1048909184},
 ["wp00.cDodgeLeft"]={1,22,5,-1048909184},
 ["wp00.cDodgeRight"]={1,23,5,-1048909184},
 ["wp00.cGuard"]={1,142,2,-981607168},
 ["wp00.cGuardReaction_Small"]={1,144,2,-1},
 ["wp00.cGuardReaction_Middle"]={1,145,2,-1},
 ["wp00.cGuardReaction_Tech"]={1,147,1,1078484480},
 ["wp00.cGuardReaction_Laser"]={1,150,6,-911296704},
 ["wp00.cAimWalk"]={1,154,6,-1804493312},
 ["wp00.cVerticalSlash"]={2,0,5,-1673173760},
 ["wp00.cStrongVerticalSlash"]={2,1,5,-1769468672},
 ["wp00.cSideSlash.2.2"]={2,2,5,225253952},
 ["wp00.cStrongSideSlash"]={2,3,1,1405301888},
 ["wp00.cUpSlash.2.4"]={2,4,1,146633456},
 ["wp00.cIdleToCharge"]={2,5,1,-421454208},
 ["wp00.cCharge"]={2,6,5,-421454208},
 ["wp00.cStrongCharge"]={2,7,5,-1811259392},
 ["wp00.cVerticalFly"]={2,9,2,1329235968},
 ["wp00.cSpiritCharge"]={2,11,5,-1156222080},
 ["wp00.cSpiritVerticalSlash"]={2,12,5,2095506176},
 ["wp00.cSpiritVerticalSlash2"]={2,13,1,2095506176},
 ["wp00.cStrike"]={2,14,1,190453744},
 ["wp00.cTackle.2.15"]={2,15,1,1652940800},
 ["wp00.cKick"]={2,16,2,-1022273984},
 ["wp00.cTackle.2.17"]={2,17,1,1449509120},
 ["wp00.cSpiritSideSlash"]={2,18,2,-101683424},
 ["wp00.cSideSlash.2.19"]={2,19,1,1081794688},
 ["wp00.cUpSlash.2.20"]={2,20,1,146633456},
 ["wp00.cIdleToParryCharge"]={2,21,1,1055490688},
 ["wp00.cParryCharge"]={2,22,5,1055490688},
 ["wp00.cParrySlash"]={2,23,1,-2072799872},
 ["wp00.cParrySlashForward"]={2,24,1,-2072799872},
 ["wp00.cCloseMove"]={2,28,5,-37629476},
 ["wp00.cCloseSlash"]={2,29,1,1516761216},
 ["wp00.cSlidingSlash2"]={2,52,1,1696071296},
 ["wp00.cGuardLaserMoveL"]={2,56,6,-911296704},
 ["wp00.cGuardLaserMoveR"]={2,57,6,-911296704},
 ["wp00.cGuardLaserMoveF"]={2,58,6,-911296704},
 ["wp00.cAimDodgeFront"]={2,60,6,-1048909184},
 ["wp00.cAimDodgeBack"]={2,61,6,-1048909184},
 ["wp00.cAimDodgeLeft"]={2,62,6,-1048909184},
 ["wp00.cAimDodgeRight"]={2,63,6,-1048909184},
 ["wp01.cWpMoveOn"]={1,1,2,-669292416},
 ["wp01.cWpFlyOn"]={1,4,1,24479},
 ["wp01.cWpFlySpOn"]={1,5,1,24479},
 ["wp01.cDodge"]={1,19,1,1521711744},
 ["wp01.cDodgeBack"]={1,21,5,1521711744},
 ["wp01.cDodgeLeft"]={1,22,5,1521711744},
 ["wp01.cDodgeRight"]={1,23,5,1521711744},
 ["wp01.cGuard"]={1,142,2,1299070464},
 ["wp01.cSlash1"]={2,0,1,1140208384},
 ["wp01.cSlash2"]={2,1,1,-91810208},
 ["wp01.cSlash3"]={2,2,1,-1},
 ["wp01.cStepSlash.2.3"]={2,3,5,771635840},
 ["wp01.cStepSlash.2.4"]={2,4,5,383522048},
 ["wp01.cSpinSlash"]={2,5,5,1418448640},
 ["wp01.cFinishSlash.2.6"]={2,6,5,937851328},
 ["wp01.cFinishSlashComboLast"]={2,7,5,937851328},
 ["wp01.cFinishSlash.2.8"]={2,8,5,937851328},
 ["wp01.cFinishSlashAttack"]={2,9,1,937851328},
 ["wp01.cFinishSlashHit"]={2,10,6,937851328},
 ["wp01.cUpperSlash.2.11"]={2,11,1,-1093479680},
 ["wp01.cDashSlash"]={2,12,1,-669292416},
 ["wp01.cSlidingSlash"]={2,13,5,-1943029120},
 ["wp01.cHorizontalSlash"]={2,14,1,-1520769024},
 ["wp01.cVerticalSlash"]={2,15,1,502005184},
 ["wp01.cSpinUpperSlash"]={2,16,1,-365669696},
 ["wp01.cSpinSlash2"]={2,17,5,-468041344},
 ["wp01.cGuardSlash"]={2,18,5,255974432},
 ["wp01.cUpperSlash.2.19"]={2,19,2,-1093479680},
 ["wp01.cShieldBash1"]={2,21,1,-1997549568},
 ["wp01.cShieldBash2"]={2,22,1,-1114434688},
 ["wp01.cShieldBash3"]={2,23,1,-439662016},
 ["wp01.cBackStepCharge"]={2,24,5,105498080},
 ["wp01.cChargeSlash"]={2,25,1,-278451072},
 ["wp01.cJumpSlash"]={2,28,1,-1979692928},
 ["wp01.cFallBash"]={2,30,1,-76675704},
 ["wp01.cFallBashLand"]={2,31,5,-76675704},
 ["wp01.cFallStab"]={2,32,1,-1201359616},
 ["wp01.cJustRushStart"]={2,48,1,-198979744},
 ["wp01.cJustRushCombo0"]={2,49,1,1378286976},
 ["wp01.cJustRushCombo1"]={2,50,1,-56063852},
 ["wp01.cJustRushCombo2"]={2,51,2,-1284260352},
 ["wp01.cJustGuardSlash"]={2,52,1,-1591131136},
 ["wp01.cAimComboStart"]={2,54,1,1897592832},
 ["wp01.cAimComboStartFly"]={2,55,1,1638854400},
 ["wp02.cDodgeFront"]={1,20,5,26229},
 ["wp02.cDodgeBack"]={1,21,5,26229},
 ["wp02.cDodgeLeft"]={1,22,5,26229},
 ["wp02.cDodgeRight"]={1,23,5,26229},
 ["wp02.cTwiceSlash"]={2,0,1,1061310464},
 ["wp02.cTwiceSlashReverse"]={2,1,1,1802004864},
 ["wp02.cWheelSlash"]={2,2,1,144065008},
 ["wp02.cSweepSlashNoCombo"]={2,3,1,927994752},
 ["wp02.cSweepSlash"]={2,4,5,927994752},
 ["wp02.cUpperSlash"]={2,5,1,-1497146240},
 ["wp02.cSpinSlash"]={2,6,2,-1541920000},
 ["wp02.cKijinReverseSlash"]={2,7,1,1562259072},
 ["wp02.cKijinTwiceSlash"]={2,8,1,-268803040},
 ["wp02.cKijinSixTimeSlash"]={2,9,1,-1092490368},
 ["wp02.cKijinMoveSlashL"]={2,10,5,1912740608},
 ["wp02.cKijinMoveSlashR"]={2,11,5,-291922400},
 ["wp02.cKijinUpperSlash"]={2,13,1,-1364415872},
 ["wp02.cKijinSpinSlash"]={2,14,6,-1318603136},
 ["wp02.cKijinTwiceSpinSlash"]={2,15,6,1443799168},
 ["wp02.cKijinChain1NoCombo"]={2,16,1,-1698437888},
 ["wp02.cKijinChain1"]={2,17,5,-1698437888},
 ["wp02.cKijinChain2"]={2,18,5,1304483584},
 ["wp02.cRanbu1"]={2,19,1,300353024},
 ["wp02.cRanbu2"]={2,20,1,1565251968},
 ["wp02.cRanbu3"]={2,21,1,72416008},
 ["wp02.cJumpSlash"]={2,26,2,995066176},
 ["wp02.cAirSpin"]={2,28,1,-719512000},
 ["wp02.cSlidingSlash"]={2,35,2,154975120},
 ["wp02.cKijinSlidingSlash"]={2,39,2,829880384},
 ["wp02.cKijinDodgeFront"]={2,43,5,1262752256},
 ["wp02.cKijinDodgeBack"]={2,44,5,1262752256},
 ["wp02.cKijinDodgeLeft"]={2,45,5,1262752256},
 ["wp02.cKijinDodgeRight"]={2,46,5,1262752256},
 ["wp02.cJustDodgeFront"]={2,48,5,24160},
 ["wp02.cJustDodgeBack"]={2,49,5,24160},
 ["wp02.cJustDodgeLeft"]={2,50,5,24160},
 ["wp02.cJustDodgeRight"]={2,51,5,24160},
 ["wp02.cJustDodgeAttack"]={2,52,2,15546},
 ["wp02.cMoveKijinOn"]={2,54,2,165650304},
 ["wp02.cAirKijinOn"]={2,55,1,1516296832},
 ["wp02.cAirKijinOff"]={2,58,1,-1},
 ["wp03.cWpMoveOn"]={1,1,1,-1997082496},
 ["wp03.cWpSpOn"]={1,2,1,621496000},
 ["wp03.cWpMoveSpOn"]={1,3,1,621496000},
 ["wp03.cWpFlyOn"]={1,4,1,1324302080},
 ["wp03.cWpFlySpOn"]={1,5,1,-1},
 ["wp03.cWpSlidingOn"]={1,6,1,1153596544},
 ["wp03.cWpSlidingSpOn"]={1,7,1,643151488},
 ["wp03.cWpMoveOff"]={1,11,1,-1},
 ["wp03.cDodge"]={1,19,1,-1443092608},
 ["wp03.cDodgeFront"]={1,20,5,-1443092608},
 ["wp03.cDodgeBack"]={1,21,5,-1443092608},
 ["wp03.cDodgeLeft"]={1,22,5,-1443092608},
 ["wp03.cDodgeRight"]={1,23,5,-1443092608},
 ["wp03.cBoostAction"]={1,175,1,23571},
 ["wp03.cSlash1NoCombo"]={2,0,1,-1997082496},
 ["wp03.cSlash1"]={2,1,1,-1997082496},
 ["wp03.cSlash2"]={2,2,1,1472591744},
 ["wp03.cSlash3"]={2,3,1,-1065507968},
 ["wp03.cStub"]={2,4,1,1455994752},
 ["wp03.cUSlash"]={2,5,1,-1036368000},
 ["wp03.cBackSlash"]={2,6,1,-37508024},
 ["wp03.cRightStepSlash"]={2,7,1,-520860032},
 ["wp03.cLeftStepSlash"]={2,8,1,-520860032},
 ["wp03.cKijinSlash1NoCombo"]={2,9,1,621496000},
 ["wp03.cKijinSlash1"]={2,10,5,621496000},
 ["wp03.cKijinSlash2"]={2,11,5,1186424448},
 ["wp03.cKijinSlash3"]={2,12,1,-1476255872},
 ["wp03.cKijinSlashRound"]={2,13,5,852602816},
 ["wp03.cRedKijinSlashFinal"]={2,14,1,-1116470656},
 ["wp03.cKijinSlashFront"]={2,15,1,762765376},
 ["wp03.cMikiriSlash"]={2,16,2,456426976},
 ["wp03.cKijinStub"]={2,17,1,22163},
 ["wp03.cKabutowariSlash"]={2,20,2,1048171072},
 ["wp03.cIaiWpOff"]={2,23,1,-1559988736},
 ["wp03.cIaiSlash"]={2,25,1,1506281344},
 ["wp03.cKijinCharge"]={2,30,1,1930738944},
 ["wp03.cJumpSlash"]={2,36,2,1324302080},
 ["wp03.cJumpSlashLand"]={2,37,5,1324302080},
 ["wp03.cKijinJumpSlash1"]={2,38,2,-1872007296},
 ["wp03.cKijinJumpSlash1Land"]={2,39,5,-1872007296},
 ["wp03.cKijinJumpSlash2"]={2,40,2,-1617475200},
 ["wp03.cKijinJumpSlash2Land"]={2,41,5,-1617475200},
 ["wp03.cKijinJumpSlash3"]={2,42,2,911617792},
 ["wp03.cKijinJumpSlash3Land"]={2,43,5,911617792},
 ["wp03.cSlidingKijinSlashLand"]={2,44,5,643151488},
 ["wp03.cBoostActionFinish.2.48"]={2,48,5,18262},
 ["wp03.cBoostActionFinish.2.49"]={2,49,5,1457},
 ["wp03.cBoostRenzokuSlashFinish"]={2,51,5,16621},
 ["wp03.cCloseSlash"]={2,53,5,14101},
 ["wp03.cCloseSlashHit"]={2,54,5,28516},
 ["wp03.cIaiMoveWpOffSlash"]={2,57,1,8722},
 ["wp04.cWpMoveOn"]={1,1,2,-2065308672},
 ["wp04.cDodge"]={1,19,1,642705152},
 ["wp04.cDodgeFront"]={1,20,5,642705152},
 ["wp04.cDodgeBack"]={1,21,5,642705152},
 ["wp04.cDodgeLeft"]={1,22,5,642705152},
 ["wp04.cDodgeRight"]={1,23,5,642705152},
 ["wp04.cWpOnSwing1"]={2,3,1,-2065308672},
 ["wp04.cWpOnSwing2"]={2,4,1,-1311797632},
 ["wp04.cSSwing"]={2,5,1,4123},
 ["wp04.cVSwing1"]={2,6,1,86757720},
 ["wp04.cVSwing2"]={2,7,1,-222720992},
 ["wp04.cVSwingMoveFront"]={2,8,1,-1},
 ["wp04.cVSwingMoveBack"]={2,9,1,-1},
 ["wp04.cVSwingMoveRight"]={2,10,1,-1},
 ["wp04.cVSwingMoveLeft"]={2,11,1,-1},
 ["wp04.cVSwingMoveToMoveFront"]={2,12,1,-1},
 ["wp04.cVSwingMoveToMoveBack"]={2,13,1,-1},
 ["wp04.cVSwingMoveToMoveRight"]={2,14,1,-1},
 ["wp04.cVSwingMoveToMoveLeft"]={2,15,1,-1},
 ["wp04.cFullSwing"]={2,16,1,1449700864},
 ["wp04.cFullSwingCharge"]={2,17,1,9109},
 ["wp04.cChargeStart"]={2,18,1,-2018062080},
 ["wp04.cCharge1Swing1"]={2,28,2,-1057375552},
 ["wp04.cCharge1Swing2"]={2,29,1,-1},
 ["wp04.cCharge2Swing"]={2,30,2,55030720},
 ["wp04.cCharge3Lash"]={2,31,2,-536417184},
 ["wp04.cCharge3Spin"]={2,32,1,-2070507264},
 ["wp04.cCharge3SpinAttack1"]={2,34,1,-32021162},
 ["wp04.cCharge3SpinAttack2"]={2,35,1,-914516160},
 ["wp04.cCharge3SpinFinish"]={2,36,1,885262336},
 ["wp04.cBounceAttack1"]={2,37,1,976256064},
 ["wp04.cBounceAttack2"]={2,38,1,1811815168},
 ["wp04.cBounceAttack3"]={2,39,1,-2102200192},
 ["wp04.cBounceAttack4"]={2,40,1,-1712032768},
 ["wp04.cBounceFinish"]={2,41,1,-232315824},
 ["wp04.cBounce1"]={2,42,1,22545},
 ["wp04.cBounce2"]={2,43,1,11513},
 ["wp04.cBounce3"]={2,44,1,28690},
 ["wp04.cBounce4"]={2,45,1,-1712032768},
 ["wp04.cBuffCharge1Swing2"]={2,47,1,1152969344},
 ["wp04.cBuffCharge2Swing"]={2,48,2,1902907008},
 ["wp04.cBuffCharge3Lash"]={2,49,2,-1},
 ["wp04.cJumpSwing"]={2,50,2,283916416},
 ["wp04.cJumpChargeFall"]={2,52,1,1528682624},
 ["wp04.cJumpChargeSwingLv1"]={2,54,2,-1742873472},
 ["wp04.cJumpChargeSwingLv2"]={2,56,2,-295488512},
 ["wp04.cJumpChargeSwingLv3"]={2,58,2,343628736},
 ["wp05.cDodge"]={1,19,1,1980534016},
 ["wp05.cDodgeFront"]={1,20,5,1980534016},
 ["wp05.cDodgeBack"]={1,21,5,1980534016},
 ["wp05.cDodgeLeft"]={1,22,5,1980534016},
 ["wp05.cDodgeRight"]={1,23,5,1980534016},
 ["wp05.cAimStub"]={2,0,5,-1457110272},
 ["wp05.cJumpSwing"]={2,6,2,1763677568},
 ["wp05.cJumpSwing_01"]={2,7,2,21298},
 ["wp05.cJumpSwing_00_01"]={2,8,2,18922},
 ["wp05.cJumpMStart"]={2,9,2,-286523680},
 ["wp05.cJumpSwingLand"]={2,10,5,-90670656},
 ["wp05.cJumpM_StartLand"]={2,11,5,1994995200},
 ["wp05.cWallDashAttackLand"]={2,13,5,1868252928},
 ["wp05.cLeftAttack"]={2,14,1,-201995088},
 ["wp05.cFrontAttack"]={2,15,1,1180191104},
 ["wp05.cRightAttack"]={2,16,1,166644960},
 ["wp05.cBackAttack"]={2,17,5,-671947712},
 ["wp05.cStrongAttack"]={2,18,1,10166},
 ["wp05.cComboStrongAttack"]={2,19,1,25824},
 ["wp05.cSmash"]={2,20,1,9336},
 ["wp05.cShortAttack00"]={2,21,5,-20758400},
 ["wp05.cShortAttack01"]={2,22,5,386094144},
 ["wp05.cShortAttack00_11"]={2,23,5,1368552832},
 ["wp05.cNewSoundAttack"]={2,25,1,-1},
 ["wp05.cMStart1"]={2,27,1,-208341008},
 ["wp05.cMStart1_SP_00"]={2,28,1,-208341008},
 ["wp05.cMStart1_SP_01"]={2,29,1,-208341008},
 ["wp05.cMStart1FrontOnly"]={2,30,1,-208341008},
 ["wp05.cMStart1_SP_00_FrontOnly"]={2,31,1,-208341008},
 ["wp05.cMStart1_SP_01_FrontOnly"]={2,32,1,-208341008},
 ["wp05.cMStart2"]={2,33,1,-1751799040},
 ["wp05.cMStart3"]={2,34,1,-1751799040},
 ["wp05.cNewAddMStartBase"]={2,42,1,-6258827},
 ["wp05.cNewAddMStartAttack00_01"]={2,43,1,-1250021248},
 ["wp05.cSpParrySoundAttack"]={2,44,1,14805},
 ["wp05.cSpParrySoundAttackEnd"]={2,45,5,-1113914624},
 ["wp05.cSpPenetrateSoundAttack"]={2,46,1,-1842698112},
 ["wp05.cSpHeal"]={2,47,1,-1354698240},
 ["wp06.cWpMoveOn"]={1,1,1,-572647232},
 ["wp06.cWpFlyOn"]={1,4,5,1297109504},
 ["wp06.cWpFlySpOn"]={1,5,1,-1390119168},
 ["wp06.cWpSlidingOn"]={1,6,1,22141902},
 ["wp06.cWpSlidingSpOn"]={1,7,1,-461137024},
 ["wp06.cDodge"]={1,19,1,590192960},
 ["wp06.cDodgeFront"]={1,20,5,590192960},
 ["wp06.cDodgeBack"]={1,21,5,590192960},
 ["wp06.cDodgeLeft"]={1,22,5,590192960},
 ["wp06.cDodgeRight"]={1,23,5,590192960},
 ["wp06.cGuard"]={1,142,1,-222102848},
 ["wp06.cGuardReaction_Small"]={1,144,1,327006624},
 ["wp06.cGuardReaction_Middle"]={1,145,1,2244},
 ["wp06.cGuardReaction_Large"]={1,146,1,2244},
 ["wp06.cGuardReaction_Tech"]={1,147,1,872382528},
 ["wp06.cGuardReaction_TechMiddle"]={1,148,1,28835},
 ["wp06.cGuardReaction_Laser"]={1,150,1,1084129152},
 ["wp06.cGuardReaction_PowerGuard"]={1,151,1,-938479488},
 ["wp06.cBoostAction"]={1,175,2,26193},
 ["wp06.cStab1"]={2,1,1,-572647232},
 ["wp06.cStab2"]={2,2,1,-61029700},
 ["wp06.cStab3"]={2,3,1,31930464},
 ["wp06.cStabUp1"]={2,4,1,-400225664},
 ["wp06.cStabUp2"]={2,5,1,-1128612864},
 ["wp06.cStabUp3"]={2,6,1,-1488459392},
 ["wp06.cFullSwing1"]={2,7,1,-1},
 ["wp06.cFullSwing2"]={2,8,1,-227934736},
 ["wp06.cFullSwing3"]={2,9,1,2049287808},
 ["wp06.cStrongStab1"]={2,10,1,-1479629056},
 ["wp06.cFinishStinger"]={2,11,1,-752102912},
 ["wp06.cFinishStingerCharge01"]={2,12,2,24016},
 ["wp06.cFinishStingerChargeSP_01"]={2,13,2,24016},
 ["wp06.cFinishCounterStinger"]={2,14,1,1959362048},
 ["wp06.cDodgeBackLong"]={2,15,5,590192960},
 ["wp06.cWpSlidingSpOnToGardLoop"]={2,16,1,27654},
 ["wp06.cGardJumpToLand"]={2,18,1,12943},
 ["wp06.cRush"]={2,19,1,-1390119168},
 ["wp06.cRushRecoil"]={2,20,1,-1},
 ["wp06.cRushStop"]={2,21,1,-531281632},
 ["wp06.cRushToJump"]={2,22,1,22141902},
 ["wp06.cRushToJumpFall"]={2,23,1,20665},
 ["wp06.cRushToTurn"]={2,24,1,20596},
 ["wp06.cRushStepLeft"]={2,25,1,26529},
 ["wp06.cRushStepRight"]={2,26,1,22806},
 ["wp06.cStinger"]={2,27,1,696236864},
 ["wp06.cStrongStinger"]={2,28,1,1253815936},
 ["wp06.cRushToTurnStab"]={2,29,1,728592256},
 ["wp06.cRushLoopToGuardLoop"]={2,30,1,1285515264},
 ["wp06.cRushReadyAir"]={2,31,1,-1390119168},
 ["wp06.cLandingToRush"]={2,32,1,-1390119168},
 ["wp06.cRushJumpStab"]={2,33,1,-1089007488},
 ["wp06.cRushToStepUp1"]={2,34,1,-1},
 ["wp06.cRushToStepUp2"]={2,35,1,-1},
 ["wp06.cRushToStepUp3"]={2,36,1,-1},
 ["wp06.cStepUpWallDashSlash"]={2,37,1,-1},
 ["wp06.cStepUpWallDashSlashJump"]={2,38,1,-1},
 ["wp06.cSlopeRushStart"]={2,39,1,105937912},
 ["wp06.cRushToSliding"]={2,40,1,105937912},
 ["wp06.cSlidingToStinger"]={2,41,1,696236864},
 ["wp06.cSlidingToStrongStinger"]={2,42,1,1253815936},
 ["wp06.cSlidingToStand"]={2,43,1,-1},
 ["wp06.cJumpStab"]={2,46,1,1297109504},
 ["wp06.cJumpStabLandStab"]={2,47,1,-880486016},
 ["wp06.cJumpStabLand"]={2,48,1,-1},
 ["wp06.cWallDashToFallStab"]={2,49,1,1297109504},
 ["wp06.cAttackCancelGuard"]={2,68,1,-222102848},
 ["wp06.cStrongStab.2.69"]={2,69,1,-1479629056},
 ["wp06.cGuardWalk"]={2,70,1,-222102848},
 ["wp06.cChargeStab"]={2,76,1,-1},
 ["wp06.cSuperGuardStart"]={2,77,1,-1209497216},
 ["wp06.cSuperGuardLoop"]={2,78,1,21271},
 ["wp06.cSuperGuardLoop_AfterReaction"]={2,79,1,30980},
 ["wp06.cSuperGuardToChargeStab"]={2,80,1,894130624},
 ["wp06.cSuperGuardEnd"]={2,81,1,757},
 ["wp06.cStrongStab.2.82"]={2,82,1,-1479629056},
 ["wp06.cCounterAttack"]={2,83,1,245901408},
 ["wp06.cStrongCounterAttack"]={2,84,1,894130624},
 ["wp06.cSuperStrongCounterAttack"]={2,85,1,16092},
 ["wp06.cSuperStrongCounterAttack_Ex"]={2,86,1,2946},
 ["wp06.cFinishCounterToGuardPoint_Small_StabUp"]={2,88,1,-400225664},
 ["wp06.cFinishCounterToGuardPoint_Small_Stab"]={2,89,1,-572647232},
 ["wp06.cFinishCounterToGuardPoint_Middle_StabUp"]={2,90,1,-400225664},
 ["wp06.cFinishCounterToGuardPoint_Middle_Stab"]={2,91,1,-572647232},
 ["wp06.cFinishCounterToGuardPoint_High_Guard"]={2,92,1,327006624},
 ["wp06.cAimAttack"]={2,93,1,1728314368},
 ["wp06.cAimAttackHitPush"]={2,94,1,-1912639616},
 ["wp06.cBoostActionAttack"]={2,95,1,21439},
 ["wp06.cParryCloseStrongStab"]={2,97,1,7096},
 ["wp07.cWpMoveOn"]={1,1,1,329682016},
 ["wp07.cDodge"]={1,19,1,-847729408},
 ["wp07.cDodgeFront"]={1,20,5,-847729408},
 ["wp07.cDodgeBack"]={1,21,5,-847729408},
 ["wp07.cDodgeLeft"]={1,22,5,-847729408},
 ["wp07.cDodgeRight"]={1,23,5,-847729408},
 ["wp07.cGuard"]={1,142,4,-1588566656},
 ["wp07.cDodgeBackLong"]={2,1,5,-847729408},
 ["wp07.cDashSlash"]={2,2,1,329682016},
 ["wp07.cMoveSlashL"]={2,3,5,6240},
 ["wp07.cMoveSlashR"]={2,4,5,6240},
 ["wp07.cMoveSlashF"]={2,5,5,6240},
 ["wp07.cUpperSlash"]={2,7,1,-1562396032},
 ["wp07.cVerticalSlash"]={2,8,1,-1347992960},
 ["wp07.cSwing"]={2,9,1,-551745024},
 ["wp07.cStab1"]={2,10,1,1940934784},
 ["wp07.cStab2"]={2,11,1,-789417920},
 ["wp07.cStab3"]={2,12,1,-1},
 ["wp07.cGuardStab1"]={2,13,5,1714223872},
 ["wp07.cGuardStab2"]={2,14,5,-1594437120},
 ["wp07.cGuardStab3"]={2,15,5,1115267328},
 ["wp07.cShoot"]={2,16,5,703375872},
 ["wp07.cShootOnlyFrontMove"]={2,17,1,703375872},
 ["wp07.cShootFrontUp"]={2,18,5,703375872},
 ["wp07.cShootUp"]={2,19,5,703375872},
 ["wp07.cChargeShoot"]={2,27,5,-43537492},
 ["wp07.cChargeShootFrontUp"]={2,28,5,-43537492},
 ["wp07.cChargeShootUp"]={2,29,5,-43537492},
 ["wp07.cFullBurst"]={2,30,5,-1677525760},
 ["wp07.cPileStab"]={2,31,1,14041},
 ["wp07.cRyuugekiStart"]={2,34,3,-26915160},
 ["wp07.cBulletFire"]={2,38,2,646080000},
 ["wp07.cBulletFireReload"]={2,39,2,372457152},
 ["wp07.cNoAmmo"]={2,40,5,-1},
 ["wp07.cNoAmmoReload.2.41"]={2,41,5,-2132440704},
 ["wp07.cNoAmmoReload.2.42"]={2,42,5,22934},
 ["wp07.cNoAmmoReload.2.43"]={2,43,5,20413},
 ["wp07.cNoAmmoReload.2.44"]={2,44,5,31085},
 ["wp07.cQuickReload.2.46"]={2,46,5,-1926268544},
 ["wp07.cQuickReload.2.47"]={2,47,5,20715},
 ["wp07.cQuickReload.2.48"]={2,48,5,629},
 ["wp07.cQuickReload.2.49"]={2,49,5,17754},
 ["wp07.cJumpStab"]={2,50,1,-1361289856},
 ["wp07.cJumpStabLand"]={2,51,5,-1361289856},
 ["wp07.cJumpSlash"]={2,52,1,452042176},
 ["wp07.cJumpSlashLand"]={2,53,5,452042176},
 ["wp08.cWpMoveOn"]={1,1,1,143967248},
 ["wp08.cWpSpOn"]={1,2,1,6337},
 ["wp08.cWpMoveSpOn"]={1,3,1,6337},
 ["wp08.cWpFlyOn"]={1,4,1,1303505024},
 ["wp08.cWpFlySpOn"]={1,5,1,318547904},
 ["wp08.cPorterRideDismountAttackLand"]={1,164,5,10498},
 ["wp08.cBoostAction"]={1,175,1,21372},
 ["wp08.cAxeVSlash"]={2,2,1,143967248},
 ["wp08.cAxeSSlash"]={2,3,5,9438},
 ["wp08.cAxeRecoverySlash"]={2,4,1,372106112},
 ["wp08.cAxeUSlash"]={2,6,1,-128645088},
 ["wp08.cAxeParryCloseMove"]={2,10,5,-1897889664},
 ["wp08.cAxeParryFinishSlash"]={2,11,1,166716544},
 ["wp08.cAxeParryFinishSlashToSword"]={2,12,1,1659893248},
 ["wp08.cAxeDashSlash"]={2,13,1,16329},
 ["wp08.cAxeDashStab"]={2,14,5,29998},
 ["wp08.cAxeBackSlash"]={2,15,5,1185187840},
 ["wp08.cAxeDempsey"]={2,16,1,-1140363264},
 ["wp08.cAxeDempseyEnd"]={2,17,5,366492192},
 ["wp08.cAxeDempseyExSlash"]={2,18,1,-255976208},
 ["wp08.cAxeDempseyFinish"]={2,19,1,-1972073600},
 ["wp08.cAxeToSwordVSlash"]={2,20,1,-1209716864},
 ["wp08.cAxeToSwordVSlashMove"]={2,21,1,-1209716864},
 ["wp08.cAxeToSwordDoubleSlash"]={2,22,1,-1887083904},
 ["wp08.cAxeStepUpToSlash"]={2,24,1,143967248},
 ["wp08.cSwordVSlashNoMove"]={2,25,1,-1084801536},
 ["wp08.cSwordVSlash"]={2,26,5,-1084801536},
 ["wp08.cSwordUSlashRight"]={2,27,5,-553980096},
 ["wp08.cSwordUSlashLeft"]={2,28,5,1855746432},
 ["wp08.cSwordDoubleSlash"]={2,29,1,150431184},
 ["wp08.cSwordIdleToDoubleSlash"]={2,30,1,150431184},
 ["wp08.cSwordSpinSlash"]={2,31,1,-1737891328},
 ["wp08.cSwordCounterSlash"]={2,32,1,-1381817088},
 ["wp08.cSwordCounterSlashSuccess"]={2,33,5,751151936},
 ["wp08.cSwordStepUpToSlash"]={2,34,1,-1084801536},
 ["wp08.cSwordDischargeStab"]={2,35,1,-28020688},
 ["wp08.cSwordDischargeStabShort"]={2,36,5,-28020688},
 ["wp08.cSwordToAxeSSlash"]={2,48,1,-210718064},
 ["wp08.cSwordToAxeDoubleSlash"]={2,49,1,1658039040},
 ["wp08.cSwordToAxeBackSlash"]={2,50,5,888503808},
 ["wp08.cSwordToAxeForwardSlash"]={2,51,1,-210718064},
 ["wp08.cSwordToAxeForwardSlashFromDodge"]={2,52,1,-210718064},
 ["wp08.cSwordToAxeForwardVSlash"]={2,53,1,-977580416},
 ["wp08.cSwordToAxeStepUpToSlash"]={2,54,5,-210718064},
 ["wp08.cAxeJumpSlash"]={2,63,1,1303505024},
 ["wp08.cAxeJumpSlashLand"]={2,64,5,457933280},
 ["wp08.cAxeSlidingJumpSlashLand"]={2,65,5,25998},
 ["wp08.cSwordJumpSlash"]={2,66,1,-1864425472},
 ["wp08.cSwordJumpSlashLand"]={2,67,5,1040853504},
 ["wp08.cSwordJumpDischargeStab"]={2,68,1,-1719602816},
 ["wp08.cAxeBoostSwitchFollowAttack"]={2,90,1,7394},
 ["wp08.cSwordBoostSwitchFollowAttack"]={2,91,1,24452},
 ["wp09.cWpMoveOn"]={1,1,1,-324722336},
 ["wp09.cWpSpOn"]={1,2,1,-731771264},
 ["wp09.cWpMoveSpOn"]={1,3,1,-731771264},
 ["wp09.cWpFlyOn"]={1,4,1,486902624},
 ["wp09.cWpFlySpOn"]={1,5,1,-1029383232},
 ["wp09.cDodge"]={1,19,1,-2059700608},
 ["wp09.cDodgeFront"]={1,20,5,-2059700608},
 ["wp09.cDodgeBack"]={1,21,5,-2059700608},
 ["wp09.cDodgeLeft"]={1,22,5,262500016},
 ["wp09.cDodgeRight"]={1,23,5,262500016},
 ["wp09.cGuard"]={1,142,2,-888161664},
 ["wp09.cSwordSlash1"]={2,0,1,-584458432},
 ["wp09.cSwordSlash2"]={2,1,1,530797824},
 ["wp09.cSwordDashSlash"]={2,2,1,-324722336},
 ["wp09.cSwordRoundSlash"]={2,3,1,1314887424},
 ["wp09.cSwordDoubleSlashCharge"]={2,4,1,-268644672},
 ["wp09.cSwordDoubleSlash"]={2,5,1,1630431488},
 ["wp09.cSwordDoubleSlashFail"]={2,6,1,1775176320},
 ["wp09.cSwordShieldAttack"]={2,7,1,-406475264},
 ["wp09.cSwordEnergyCharge"]={2,8,5,327145088},
 ["wp09.cSwordEnergyChargeFail"]={2,9,5,327145088},
 ["wp09.cSwordEnhanceShiled"]={2,10,1,-1699645312},
 ["wp09.cSwordEnergySlashCharge"]={2,11,5,466667072},
 ["wp09.cSwordEnergySlash"]={2,12,1,-296247648},
 ["wp09.cSwordMoveSlash"]={2,13,5,11867},
 ["wp09.cAxeDSlash"]={2,25,1,441448704},
 ["wp09.cAxeBackSlash"]={2,26,5,1907177728},
 ["wp09.cAxeLeftSlash"]={2,27,5,25454},
 ["wp09.cAxeRightSlash"]={2,28,5,17},
 ["wp09.cAxeUSlash"]={2,29,1,-2127622656},
 ["wp09.cAxeVSlash"]={2,30,1,1581908864},
 ["wp09.cAxeSSlash"]={2,31,1,-1014608640},
 ["wp09.cAxeAttributeSlash1"]={2,32,1,794588032},
 ["wp09.cAxeAttributeSlash1Front"]={2,33,1,12658},
 ["wp09.cAxeAttributeSlash2"]={2,34,1,-1440144640},
 ["wp09.cAxeDischargeStart.2.35"]={2,35,1,-1889821952},
 ["wp09.cAxeDischargeSlash"]={2,36,1,1635818112},
 ["wp09.cAxeDischargeSlash2"]={2,37,1,1126951936},
 ["wp09.cAxeFinishDischargeSlash"]={2,38,1,266499504},
 ["wp09.cAxeDischargeStart.2.39"]={2,39,1,-853937984},
 ["wp09.cAxeSuperDischargeSlash"]={2,40,1,2057398656},
 ["wp09.cAxeSuperDischargeEnd"]={2,41,1,1449468160},
 ["wp09.cAxeEnhanceAttack"]={2,42,1,-1536274816},
 ["wp09.cChangeSwordToAxeAttack"]={2,43,1,-1598306688},
 ["wp09.cChangeAxeToSwordAttack"]={2,44,1,2051596032},
 ["wp09.cAxeDischargeCancelToSwordAttack"]={2,45,1,-1288729984},
 ["wp09.cSwordJumpSlash"]={2,46,1,486902624},
 ["wp09.cAxeJumpSlash"]={2,47,1,143085280},
 ["wp09.cSwordJumpSlashLand"]={2,48,5,937742400},
 ["wp09.cAxeJumpSlashLand"]={2,49,5,-1434258432},
 ["wp09.cSlidingSlash"]={2,59,1,79},
 ["wp09.cSwordAimSlash"]={2,63,1,1244106368},
 ["wp09.cAxeAimSlash"]={2,64,1,1132826496},
 ["wp09.cAimSlashSpinHit"]={2,66,5,-869095232},
 ["wp09.cBoostAxeActionGuardSuccess"]={2,67,5,6676},
 ["wp09.cBoostSuperDischargeSlash"]={2,68,1,23919},
 ["wp09.cBoostSuperDischargeSlashMove"]={2,69,1,23919},
 ["wp09.cAxeDischargeSlash2Start"]={2,70,1,19907},
 ["wp09.cBoostSwordEnergySlashCharge"]={2,72,5,18276},
 ["wp09.cBoostSwordEnergySlash"]={2,73,1,5232},
 ["wp09.cBoostSwordEnergySlashNoCharge"]={2,74,1,5232},
 ["wp10.cWpMoveOn"]={1,1,5,1401028864},
 ["wp10.cDodge"]={1,19,1,479776096},
 ["wp10.cBatonUSlash"]={2,0,1,-116916480},
 ["wp10.cBatonVSlash"]={2,1,1,-1983561600},
 ["wp10.cBatonWSlash"]={2,2,1,2014867968},
 ["wp10.cBatonSSlash"]={2,3,1,-2131028480},
 ["wp10.cBatonFinish"]={2,4,1,2066406784},
 ["wp10.cBatonUSlashSuper"]={2,5,1,378074688},
 ["wp10.cBatonVSlashSuper"]={2,6,1,-1722159104},
 ["wp10.cBatonWSlashSuper"]={2,7,1,45022504},
 ["wp10.cBatonFSlash"]={2,8,1,1401028864},
 ["wp10.cBatonBSlash"]={2,9,5,-1195963904},
 ["wp10.cBatonSSlashSuper"]={2,10,1,642398208},
 ["wp10.cBatonSpinSlashSuper"]={2,11,1,-587319424},
 ["wp10.cBatonUpSlashSuper"]={2,12,1,1212529024},
 ["wp10.cSelfJumpLand.2.14"]={2,14,5,1231617920},
 ["wp10.cBatonMoveAttackNoCombo.2.15"]={2,15,1,21577},
 ["wp10.cBatonMoveAttackNoCombo.2.16"]={2,16,1,21577},
 ["wp10.cBatonMoveAttack.2.17"]={2,17,5,21577},
 ["wp10.cBatonMoveAttack.2.18"]={2,18,5,21577},
 ["wp10.cBatonMoveAttack2.2.19"]={2,19,5,9764},
 ["wp10.cBatonMoveAttack2.2.20"]={2,20,5,9764},
 ["wp10.cHoldAttack"]={2,21,2,-851556800},
 ["wp10.cHoldAttackSuper"]={2,22,2,-922212864},
 ["wp10.cBatonMarking"]={2,31,5,25885},
 ["wp10.cBatonMarkingAir"]={2,32,2,289965312},
 ["wp10.cBatonMarkingAirLanding"]={2,33,5,1195924096},
 ["wp10.cSelfJumpNoCombo"]={2,34,1,-1303595904},
 ["wp10.cSelfJumpLand.2.36"]={2,36,5,1231617920},
 ["wp10.cBatonJSlashLand"]={2,46,5,-447622464},
 ["wp10.cBatonJMoveSlashLand"]={2,49,5,341413600},
 ["wp10.cBatonJDiveAttackLand"]={2,51,5,-295633312},
 ["wp10.cBatonJDiveAttackLandSuper"]={2,52,5,1656416768},
 ["wp10.cBatonMarkingFront"]={2,57,5,25885},
 ["wp10.cBatonMarkingBack"]={2,58,5,25885},
 ["wp10.cBatonMarkingLeft"]={2,59,5,25885},
 ["wp10.cBatonMarkingRight"]={2,60,5,25885},
 ["wp10.cBatonMarkingSecond"]={2,61,1,30212},
 ["wp10.cBoostBatonSpinSlashSuper"]={2,63,1,10456},
 ["wp10.cBatonJHoldAttack"]={2,66,2,15894},
 ["wp10.cBatonJHoldAttackLand"]={2,67,5,26494},
 ["wp10.cExNeutralTriAttack"]={2,68,1,13536},
 ["wp10.cBoostHoldAttackSecondHalf"]={2,69,6,5083},
 ["wp10.cBoostHoldAttackSuperSecondHalf"]={2,70,6,30312},
 ["wp11.cDodge"]={1,19,2,1424716672},
 ["wp11.cDodgeBack"]={1,21,5,1424716672},
 ["wp11.cChargeStep"]={2,8,2,1920365056},
 ["wp11.cJumpSlash"]={2,21,2,-2064852096},
 ["wp11.cJumpCharge"]={2,23,2,1505821696},
 ["wp12.cDodge"]={1,19,1,-59616120},
 ["wp12.cDodgeFront"]={1,20,5,-59616120},
 ["wp12.cDodgeBack"]={1,21,5,-59616120},
 ["wp12.cDodgeLeft"]={1,22,5,-59616120},
 ["wp12.cDodgeRight"]={1,23,5,-59616120},
 ["wp12.cPorterDismountJumpOff"]={1,162,1,1249875840},
 ["wp12.cShootMiddleFly"]={2,4,1,2133542528},
 ["wp12.cShootHighFly"]={2,5,1,2133542528},
 ["wp12.cShootTripleFly"]={2,6,1,2133542528},
 ["wp12.cStepDodgeFront"]={2,8,1,1424290944},
 ["wp13.cDodge"]={1,19,1,1852918144},
 ["wp13.cShootMiddleFly"]={2,29,1,1622759808},
 ["wp13.cShootHighFly"]={2,30,1,1622759808},
 ["wp13.cShootWeakPointShotFry"]={2,31,1,709347648},
 ["wp13.cShootRapidFly"]={2,32,1,1622759808},
 ["wp13.cStepDodgeFront.2.45"]={2,45,1,124317424},
 ["wp13.cStepDodgeFront.2.46"]={2,46,5,124317424},
 ["wp13.cStepDodgeBack"]={2,47,5,124317424},
 ["wp13.cStepDodgeLeft"]={2,48,5,124317424},
 ["wp13.cStepDodgeRight"]={2,49,5,124317424},
} or { 
 ["wp00.cWpOn"]={1,0,1,965163840},
 ["wp00.cWpSpOn"]={1,2,2,-981607168},
 ["wp00.cWpMoveSpOn"]={1,3,2,-981607168},
 ["wp00.cWpFlyOn"]={1,4,1,1329235968},
 ["wp00.cWpFlySpOn"]={1,5,1,1696071296},
 ["wp00.cDodge"]={1,19,1,-1048909184},
 ["wp00.cDodgeBack"]={1,21,5,-1048909184},
 ["wp00.cDodgeLeft"]={1,22,5,-1048909184},
 ["wp00.cDodgeRight"]={1,23,5,-1048909184},
 ["wp00.cGuard"]={1,141,2,-981607168},
 ["wp00.cGuardReaction_Small"]={1,143,2,-1},
 ["wp00.cGuardReaction_Middle"]={1,144,2,-1},
 ["wp00.cGuardReaction_Tech"]={1,146,1,1078484480},
 ["wp00.cGuardReaction_Laser"]={1,149,6,-911296704},
 ["wp00.cAimWalk"]={1,153,6,-1804493312},
 ["wp00.cVerticalSlash"]={2,0,5,-1673173760},
 ["wp00.cStrongVerticalSlash"]={2,1,5,-1769468672},
 ["wp00.cSideSlash.2.2"]={2,2,5,225253952},
 ["wp00.cStrongSideSlash"]={2,3,1,1405301888},
 ["wp00.cUpSlash.2.4"]={2,4,1,146633456},
 ["wp00.cIdleToCharge"]={2,5,1,-421454208},
 ["wp00.cCharge"]={2,6,5,-421454208},
 ["wp00.cStrongCharge"]={2,7,5,-1811259392},
 ["wp00.cVerticalFly"]={2,9,2,1329235968},
 ["wp00.cSpiritCharge"]={2,11,5,-1156222080},
 ["wp00.cSpiritVerticalSlash"]={2,12,5,2095506176},
 ["wp00.cSpiritVerticalSlash2"]={2,13,1,2095506176},
 ["wp00.cStrike"]={2,14,1,190453744},
 ["wp00.cTackle.2.15"]={2,15,1,1652940800},
 ["wp00.cKick"]={2,16,2,-1022273984},
 ["wp00.cTackle.2.17"]={2,17,1,1449509120},
 ["wp00.cSpiritSideSlash"]={2,18,2,-101683424},
 ["wp00.cSideSlash.2.19"]={2,19,1,1081794688},
 ["wp00.cUpSlash.2.20"]={2,20,1,146633456},
 ["wp00.cIdleToParryCharge"]={2,21,1,1055490688},
 ["wp00.cParryCharge"]={2,22,5,1055490688},
 ["wp00.cParrySlash"]={2,23,1,-2072799872},
 ["wp00.cParrySlashForward"]={2,24,1,-2072799872},
 ["wp00.cCloseMove"]={2,28,5,-37629476},
 ["wp00.cCloseSlash"]={2,29,1,1516761216},
 ["wp00.cSlidingSlash2"]={2,52,1,1696071296},
 ["wp00.cGuardLaserMoveL"]={2,56,6,-911296704},
 ["wp00.cGuardLaserMoveR"]={2,57,6,-911296704},
 ["wp00.cGuardLaserMoveF"]={2,58,6,-911296704},
 ["wp00.cAimDodgeFront"]={2,60,6,-1048909184},
 ["wp00.cAimDodgeBack"]={2,61,6,-1048909184},
 ["wp00.cAimDodgeLeft"]={2,62,6,-1048909184},
 ["wp00.cAimDodgeRight"]={2,63,6,-1048909184},
 ["wp01.cWpMoveOn"]={1,1,2,-669292416},
 ["wp01.cWpFlyOn.1.4"]={1,4,1,-1979692928},
 ["wp01.cWpFlySpOn"]={1,5,1,-1979692928},
 ["wp01.cDodge"]={1,19,1,1521711744},
 ["wp01.cDodgeBack"]={1,21,5,1521711744},
 ["wp01.cDodgeLeft"]={1,22,5,1521711744},
 ["wp01.cDodgeRight"]={1,23,5,1521711744},
 ["wp01.cGuard"]={1,141,2,1299070464},
 ["wp01.cSlash1"]={2,0,1,1140208384},
 ["wp01.cSlash2"]={2,1,1,-91810208},
 ["wp01.cSlash3"]={2,2,1,-1},
 ["wp01.cStepSlash.2.3"]={2,3,5,771635840},
 ["wp01.cStepSlash.2.4"]={2,4,5,383522048},
 ["wp01.cSpinSlash"]={2,5,5,1418448640},
 ["wp01.cFinishSlash.2.6"]={2,6,5,937851328},
 ["wp01.cFinishSlashComboLast"]={2,7,5,937851328},
 ["wp01.cFinishSlash.2.8"]={2,8,5,937851328},
 ["wp01.cFinishSlashAttack"]={2,9,1,937851328},
 ["wp01.cFinishSlashHit"]={2,10,6,937851328},
 ["wp01.cUpperSlash.2.11"]={2,11,1,-1093479680},
 ["wp01.cDashSlash"]={2,12,1,-669292416},
 ["wp01.cSlidingSlash"]={2,13,5,-1943029120},
 ["wp01.cHorizontalSlash"]={2,14,1,-1520769024},
 ["wp01.cVerticalSlash"]={2,15,1,502005184},
 ["wp01.cSpinUpperSlash"]={2,16,1,-365669696},
 ["wp01.cSpinSlash2"]={2,17,5,-468041344},
 ["wp01.cGuardSlash"]={2,18,5,255974432},
 ["wp01.cUpperSlash.2.19"]={2,19,2,-1093479680},
 ["wp01.cShieldBash1"]={2,21,1,-1997549568},
 ["wp01.cShieldBash2"]={2,22,1,-1114434688},
 ["wp01.cShieldBash3"]={2,23,1,-439662016},
 ["wp01.cBackStepCharge"]={2,24,5,105498080},
 ["wp01.cChargeSlash"]={2,25,1,-278451072},
 ["wp01.cWpFlyOn.2.28"]={2,28,1,-1979692928},
 ["wp01.cFallBash"]={2,30,1,-76675704},
 ["wp01.cFallBashLand"]={2,31,5,-76675704},
 ["wp01.cFallStab"]={2,32,1,-1201359616},
 ["wp01.cJustRushStart"]={2,48,1,-198979744},
 ["wp01.cJustRushCombo0"]={2,49,1,1378286976},
 ["wp01.cJustRushCombo1"]={2,50,1,-56063852},
 ["wp01.cJustRushCombo2"]={2,51,2,-1284260352},
 ["wp01.cJustGuardSlash"]={2,52,1,-1591131136},
 ["wp01.cAimComboStart"]={2,54,1,1897592832},
 ["wp01.cAimComboStartFly"]={2,55,1,1638854400},
 ["wp02.cDodgeFront"]={1,20,5,26229},
 ["wp02.cDodgeBack"]={1,21,5,26229},
 ["wp02.cDodgeLeft"]={1,22,5,26229},
 ["wp02.cDodgeRight"]={1,23,5,26229},
 ["wp02.cTwiceSlash"]={2,0,1,1061310464},
 ["wp02.cTwiceSlashReverse"]={2,1,1,1802004864},
 ["wp02.cWheelSlash"]={2,2,1,144065008},
 ["wp02.cSweepSlashNoCombo"]={2,3,1,927994752},
 ["wp02.cSweepSlash"]={2,4,5,927994752},
 ["wp02.cUpperSlash"]={2,5,1,-1497146240},
 ["wp02.cSpinSlash"]={2,6,2,-1541920000},
 ["wp02.cKijinReverseSlash"]={2,7,1,1562259072},
 ["wp02.cKijinTwiceSlash"]={2,8,1,-268803040},
 ["wp02.cKijinSixTimeSlash"]={2,9,1,-1092490368},
 ["wp02.cKijinMoveSlashL"]={2,10,5,1912740608},
 ["wp02.cKijinMoveSlashR"]={2,11,5,-291922400},
 ["wp02.cKijinUpperSlash"]={2,13,1,-1364415872},
 ["wp02.cKijinSpinSlash"]={2,14,6,-1318603136},
 ["wp02.cKijinTwiceSpinSlash"]={2,15,6,1443799168},
 ["wp02.cKijinChain1NoCombo"]={2,16,1,-1698437888},
 ["wp02.cKijinChain1"]={2,17,5,-1698437888},
 ["wp02.cKijinChain2"]={2,18,5,1304483584},
 ["wp02.cRanbu1"]={2,19,1,300353024},
 ["wp02.cRanbu2"]={2,20,1,1565251968},
 ["wp02.cRanbu3"]={2,21,1,72416008},
 ["wp02.cJumpSlash"]={2,26,2,995066176},
 ["wp02.cAirSpin"]={2,28,1,-719512000},
 ["wp02.cSlidingSlash"]={2,35,2,154975120},
 ["wp02.cKijinSlidingSlash"]={2,39,2,829880384},
 ["wp02.cKijinDodgeFront"]={2,43,5,1262752256},
 ["wp02.cKijinDodgeBack"]={2,44,5,1262752256},
 ["wp02.cKijinDodgeLeft"]={2,45,5,1262752256},
 ["wp02.cKijinDodgeRight"]={2,46,5,1262752256},
 ["wp02.cJustDodgeFront"]={2,48,5,-391958560},
 ["wp02.cJustDodgeBack"]={2,49,5,-391958560},
 ["wp02.cJustDodgeLeft"]={2,50,5,-391958560},
 ["wp02.cJustDodgeRight"]={2,51,5,-391958560},
 ["wp02.cJustDodgeAttack"]={2,52,2,15546},
 ["wp02.cMoveKijinOn"]={2,54,2,165650304},
 ["wp02.cAirKijinOn"]={2,55,1,1516296832},
 ["wp02.cAirKijinOff"]={2,58,1,-1},
 ["wp03.cWpMoveOn"]={1,1,1,-1997082496},
 ["wp03.cWpSpOn"]={1,2,1,621496000},
 ["wp03.cWpMoveSpOn"]={1,3,1,621496000},
 ["wp03.cWpFlyOn"]={1,4,1,1324302080},
 ["wp03.cWpFlySpOn"]={1,5,1,-1},
 ["wp03.cWpSlidingOn"]={1,6,1,1153596544},
 ["wp03.cWpSlidingSpOn"]={1,7,1,643151488},
 ["wp03.cWpMoveOff"]={1,11,1,-1},
 ["wp03.cDodge"]={1,19,1,-1443092608},
 ["wp03.cDodgeFront"]={1,20,5,-1443092608},
 ["wp03.cDodgeBack"]={1,21,5,-1443092608},
 ["wp03.cDodgeLeft"]={1,22,5,-1443092608},
 ["wp03.cDodgeRight"]={1,23,5,-1443092608},
 ["wp03.cSlash1NoCombo"]={2,0,1,-1997082496},
 ["wp03.cSlash1"]={2,1,1,-1997082496},
 ["wp03.cSlash2"]={2,2,1,1472591744},
 ["wp03.cSlash3"]={2,3,1,-1065507968},
 ["wp03.cStub"]={2,4,1,1455994752},
 ["wp03.cUSlash"]={2,5,1,-1036368000},
 ["wp03.cBackSlash"]={2,6,1,-37508024},
 ["wp03.cRightStepSlash"]={2,7,1,-520860032},
 ["wp03.cLeftStepSlash"]={2,8,1,-520860032},
 ["wp03.cKijinSlash1NoCombo"]={2,9,1,621496000},
 ["wp03.cKijinSlash1"]={2,10,5,621496000},
 ["wp03.cKijinSlash2"]={2,11,5,1186424448},
 ["wp03.cKijinSlash3"]={2,12,1,-1476255872},
 ["wp03.cKijinSlashRound"]={2,13,5,852602816},
 ["wp03.cRedKijinSlashFinal"]={2,14,1,-1116470656},
 ["wp03.cKijinSlashFront"]={2,15,1,762765376},
 ["wp03.cMikiriSlash"]={2,16,2,456426976},
 ["wp03.cKijinStub"]={2,17,1,22163},
 ["wp03.cKabutowariSlash"]={2,20,2,1048171072},
 ["wp03.cIaiWpOff"]={2,23,1,-1559988736},
 ["wp03.cIaiSlash"]={2,25,1,1506281344},
 ["wp03.cKijinCharge"]={2,30,1,1930738944},
 ["wp03.cJumpSlash"]={2,36,2,1324302080},
 ["wp03.cJumpSlashLand"]={2,37,5,1324302080},
 ["wp03.cKijinJumpSlash1"]={2,38,2,-1872007296},
 ["wp03.cKijinJumpSlash1Land"]={2,39,5,-1872007296},
 ["wp03.cKijinJumpSlash2"]={2,40,2,-1617475200},
 ["wp03.cKijinJumpSlash2Land"]={2,41,5,-1617475200},
 ["wp03.cKijinJumpSlash3"]={2,42,2,911617792},
 ["wp03.cKijinJumpSlash3Land"]={2,43,5,911617792},
 ["wp03.cSlidingKijinSlashLand"]={2,44,5,643151488},
 ["wp04.cWpMoveOn"]={1,1,2,-2065308672},
 ["wp04.cDodge"]={1,19,1,642705152},
 ["wp04.cDodgeFront"]={1,20,5,642705152},
 ["wp04.cDodgeBack"]={1,21,5,642705152},
 ["wp04.cDodgeLeft"]={1,22,5,642705152},
 ["wp04.cDodgeRight"]={1,23,5,642705152},
 ["wp04.cWpOnSwing1"]={2,3,1,-2065308672},
 ["wp04.cWpOnSwing2"]={2,4,1,-1311797632},
 ["wp04.cSSwing"]={2,5,1,1197847424},
 ["wp04.cVSwing1"]={2,6,1,86757720},
 ["wp04.cVSwing2"]={2,7,1,-222720992},
 ["wp04.cVSwingMoveFront"]={2,8,1,-1},
 ["wp04.cVSwingMoveBack"]={2,9,1,-1},
 ["wp04.cVSwingMoveRight"]={2,10,1,-1},
 ["wp04.cVSwingMoveLeft"]={2,11,1,-1},
 ["wp04.cVSwingMoveToMoveFront"]={2,12,1,-1},
 ["wp04.cVSwingMoveToMoveBack"]={2,13,1,-1},
 ["wp04.cVSwingMoveToMoveRight"]={2,14,1,-1},
 ["wp04.cVSwingMoveToMoveLeft"]={2,15,1,-1},
 ["wp04.cFullSwing"]={2,16,1,1449700864},
 ["wp04.cFullSwingCharge"]={2,17,1,43491296},
 ["wp04.cChargeStart"]={2,18,1,-2018062080},
 ["wp04.cCharge1Swing1"]={2,28,2,-1057375552},
 ["wp04.cCharge1Swing2"]={2,29,1,-1},
 ["wp04.cCharge2Swing"]={2,30,2,55030720},
 ["wp04.cCharge3Lash"]={2,31,2,-536417184},
 ["wp04.cCharge3Spin"]={2,32,1,-2070507264},
 ["wp04.cCharge3SpinAttack1"]={2,34,1,-32021162},
 ["wp04.cCharge3SpinAttack2"]={2,35,1,-914516160},
 ["wp04.cCharge3SpinFinish"]={2,36,1,885262336},
 ["wp04.cBounceAttack1"]={2,37,1,976256064},
 ["wp04.cBounceAttack2"]={2,38,1,1811815168},
 ["wp04.cBounceAttack3"]={2,39,1,-2102200192},
 ["wp04.cBounceAttack4"]={2,40,1,-1712032768},
 ["wp04.cBounceFinish"]={2,41,1,-232315824},
 ["wp04.cBounce1"]={2,42,1,976256064},
 ["wp04.cBounce2"]={2,43,1,1811815168},
 ["wp04.cBounce3"]={2,44,1,-2102200192},
 ["wp04.cBounce4"]={2,45,1,-1712032768},
 ["wp04.cBuffCharge1Swing2"]={2,47,1,1152969344},
 ["wp04.cBuffCharge2Swing"]={2,48,2,1902907008},
 ["wp04.cBuffCharge3Lash"]={2,49,2,-1},
 ["wp04.cJumpSwing"]={2,50,2,283916416},
 ["wp04.cJumpChargeFall"]={2,52,1,1528682624},
 ["wp04.cJumpChargeSwingLv1"]={2,54,2,-1742873472},
 ["wp04.cJumpChargeSwingLv2"]={2,56,2,-295488512},
 ["wp04.cJumpChargeSwingLv3"]={2,58,2,343628736},
 ["wp05.cDodge"]={1,19,1,1980534016},
 ["wp05.cDodgeFront"]={1,20,5,1980534016},
 ["wp05.cDodgeBack"]={1,21,5,1980534016},
 ["wp05.cDodgeLeft"]={1,22,5,1980534016},
 ["wp05.cDodgeRight"]={1,23,5,1980534016},
 ["wp05.cAimStub"]={2,0,5,-1457110272},
 ["wp05.cJumpSwing"]={2,6,2,1763677568},
 ["wp05.cJumpSwing_01"]={2,7,2,21298},
 ["wp05.cJumpSwing_00_01"]={2,8,2,18922},
 ["wp05.cJumpMStart"]={2,9,2,-286523680},
 ["wp05.cJumpSwingLand"]={2,10,5,-90670656},
 ["wp05.cJumpM_StartLand"]={2,11,5,1994995200},
 ["wp05.cWallDashAttackLand"]={2,13,5,1868252928},
 ["wp05.cLeftAttack"]={2,14,1,-201995088},
 ["wp05.cFrontAttack"]={2,15,1,1180191104},
 ["wp05.cRightAttack"]={2,16,1,166644960},
 ["wp05.cBackAttack"]={2,17,5,-671947712},
 ["wp05.cStrongAttack"]={2,18,1,-787884800},
 ["wp05.cComboStrongAttack"]={2,19,1,2056927744},
 ["wp05.cSmash"]={2,20,1,800331776},
 ["wp05.cShortAttack00"]={2,21,5,-20758400},
 ["wp05.cShortAttack01"]={2,22,5,386094144},
 ["wp05.cShortAttack00_11"]={2,23,5,1368552832},
 ["wp05.cNewSoundAttack"]={2,25,1,-1},
 ["wp05.cMStart1"]={2,27,1,-208341008},
 ["wp05.cMStart1_SP_00"]={2,28,1,-208341008},
 ["wp05.cMStart1_SP_01"]={2,29,1,-208341008},
 ["wp05.cMStart1FrontOnly"]={2,30,1,-208341008},
 ["wp05.cMStart1_SP_00_FrontOnly"]={2,31,1,-208341008},
 ["wp05.cMStart1_SP_01_FrontOnly"]={2,32,1,-208341008},
 ["wp05.cMStart2"]={2,33,1,-1751799040},
 ["wp05.cMStart3"]={2,34,1,-1751799040},
 ["wp05.cNewAddMStartBase"]={2,42,1,-6258827},
 ["wp05.cNewAddMStartAttack00_01"]={2,43,1,-1250021248},
 ["wp05.cSpParrySoundAttack"]={2,44,1,14805},
 ["wp05.cSpParrySoundAttackEnd"]={2,45,5,-1113914624},
 ["wp05.cSpPenetrateSoundAttack"]={2,46,1,-1842698112},
 ["wp05.cSpHeal"]={2,47,1,-1354698240},
 ["wp06.cWpMoveOn"]={1,1,1,-572647232},
 ["wp06.cWpFlyOn"]={1,4,5,1297109504},
 ["wp06.cWpFlySpOn"]={1,5,1,-1390119168},
 ["wp06.cWpSlidingOn"]={1,6,1,22141902},
 ["wp06.cWpSlidingSpOn"]={1,7,1,-461137024},
 ["wp06.cDodge"]={1,19,1,590192960},
 ["wp06.cDodgeFront"]={1,20,5,590192960},
 ["wp06.cDodgeBack"]={1,21,5,590192960},
 ["wp06.cDodgeLeft"]={1,22,5,590192960},
 ["wp06.cDodgeRight"]={1,23,5,590192960},
 ["wp06.cGuard"]={1,141,1,-222102848},
 ["wp06.cGuardReaction_Small"]={1,143,1,327006624},
 ["wp06.cGuardReaction_Middle"]={1,144,1,2244},
 ["wp06.cGuardReaction_Large"]={1,145,1,2244},
 ["wp06.cGuardReaction_Tech"]={1,146,1,872382528},
 ["wp06.cGuardReaction_TechMiddle"]={1,147,1,28835},
 ["wp06.cGuardReaction_Laser"]={1,149,1,1084129152},
 ["wp06.cGuardReaction_PowerGuard"]={1,150,1,-938479488},
 ["wp06.cStab1"]={2,1,1,-572647232},
 ["wp06.cStab2"]={2,2,1,-61029700},
 ["wp06.cStab3"]={2,3,1,31930464},
 ["wp06.cStabUp1"]={2,4,1,-400225664},
 ["wp06.cStabUp2"]={2,5,1,-1128612864},
 ["wp06.cStabUp3"]={2,6,1,-1488459392},
 ["wp06.cFullSwing1"]={2,7,1,-1},
 ["wp06.cFullSwing2"]={2,8,1,-227934736},
 ["wp06.cFullSwing3"]={2,9,1,2049287808},
 ["wp06.cStrongStab1"]={2,10,1,-1479629056},
 ["wp06.cFinishStinger"]={2,11,1,-752102912},
 ["wp06.cFinishStingerCharge01"]={2,12,2,24016},
 ["wp06.cFinishStingerChargeSP_01"]={2,13,2,24016},
 ["wp06.cFinishCounterStinger"]={2,14,1,1959362048},
 ["wp06.cDodgeBackLong"]={2,15,5,590192960},
 ["wp06.cWpSlidingSpOnToGardLoop"]={2,16,1,27654},
 ["wp06.cGardJumpToLand"]={2,18,1,12943},
 ["wp06.cRush"]={2,19,1,-1390119168},
 ["wp06.cRushRecoil"]={2,20,1,-1},
 ["wp06.cRushStop"]={2,21,1,-531281632},
 ["wp06.cRushToJump"]={2,22,1,22141902},
 ["wp06.cRushToJumpFall"]={2,23,1,20665},
 ["wp06.cRushToTurn"]={2,24,1,1210626816},
 ["wp06.cRushStepLeft"]={2,25,1,1760401280},
 ["wp06.cRushStepRight"]={2,26,1,1760401280},
 ["wp06.cStinger"]={2,27,1,696236864},
 ["wp06.cStrongStinger"]={2,28,1,1253815936},
 ["wp06.cRushToTurnStab"]={2,29,1,728592256},
 ["wp06.cRushLoopToGuardLoop"]={2,30,1,1285515264},
 ["wp06.cRushReadyAir"]={2,31,1,-1390119168},
 ["wp06.cLandingToRush"]={2,32,1,-1390119168},
 ["wp06.cRushJumpStab"]={2,33,1,-1089007488},
 ["wp06.cRushToStepUp1"]={2,34,1,-1},
 ["wp06.cRushToStepUp2"]={2,35,1,-1},
 ["wp06.cRushToStepUp3"]={2,36,1,-1},
 ["wp06.cStepUpWallDashSlash"]={2,37,1,-1},
 ["wp06.cStepUpWallDashSlashJump"]={2,38,1,-1},
 ["wp06.cSlopeRushStart"]={2,39,1,105937912},
 ["wp06.cRushToSliding"]={2,40,1,105937912},
 ["wp06.cSlidingToStinger"]={2,41,1,696236864},
 ["wp06.cSlidingToStrongStinger"]={2,42,1,1253815936},
 ["wp06.cSlidingToStand"]={2,43,1,-1},
 ["wp06.cJumpStab"]={2,46,1,1297109504},
 ["wp06.cJumpStabLandStab"]={2,47,1,-880486016},
 ["wp06.cJumpStabLand"]={2,48,1,-1},
 ["wp06.cWallDashToFallStab"]={2,49,1,1297109504},
 ["wp06.cAttackCancelGuard"]={2,68,1,-222102848},
 ["wp06.cStrongStab.2.69"]={2,69,1,-1479629056},
 ["wp06.cGuardWalk"]={2,70,1,-222102848},
 ["wp06.cChargeStab"]={2,76,1,-1},
 ["wp06.cSuperGuardStart"]={2,77,1,-1209497216},
 ["wp06.cSuperGuardLoop"]={2,78,1,21271},
 ["wp06.cSuperGuardLoop_AfterReaction"]={2,79,1,30980},
 ["wp06.cSuperGuardToChargeStab"]={2,80,1,894130624},
 ["wp06.cSuperGuardEnd"]={2,81,1,757},
 ["wp06.cStrongStab.2.82"]={2,82,1,-1479629056},
 ["wp06.cCounterAttack"]={2,83,1,245901408},
 ["wp06.cStrongCounterAttack"]={2,84,1,894130624},
 ["wp06.cSuperStrongCounterAttack"]={2,85,1,16092},
 ["wp06.cSuperStrongCounterAttack_Ex"]={2,86,1,2946},
 ["wp06.cFinishCounterToGuardPoint_Small_StabUp"]={2,88,1,-400225664},
 ["wp06.cFinishCounterToGuardPoint_Small_Stab"]={2,89,1,-572647232},
 ["wp06.cFinishCounterToGuardPoint_Middle_StabUp"]={2,90,1,-400225664},
 ["wp06.cFinishCounterToGuardPoint_Middle_Stab"]={2,91,1,-572647232},
 ["wp06.cFinishCounterToGuardPoint_High_Guard"]={2,92,1,327006624},
 ["wp06.cAimAttack"]={2,93,1,1728314368},
 ["wp06.cAimAttackHitPush"]={2,94,1,-1912639616},
 ["wp07.cWpMoveOn"]={1,1,1,329682016},
 ["wp07.cDodge"]={1,19,1,-847729408},
 ["wp07.cDodgeFront"]={1,20,5,-847729408},
 ["wp07.cDodgeBack"]={1,21,5,-847729408},
 ["wp07.cDodgeLeft"]={1,22,5,-847729408},
 ["wp07.cDodgeRight"]={1,23,5,-847729408},
 ["wp07.cGuard"]={1,141,4,-1588566656},
 ["wp07.cDodgeBackLong"]={2,1,5,-847729408},
 ["wp07.cDashSlash"]={2,2,1,329682016},
 ["wp07.cMoveSlashL"]={2,3,5,1671040640},
 ["wp07.cMoveSlashR"]={2,4,5,1671040640},
 ["wp07.cMoveSlashF"]={2,5,5,1671040640},
 ["wp07.cUpperSlash"]={2,7,1,-1562396032},
 ["wp07.cVerticalSlash"]={2,8,1,-1347992960},
 ["wp07.cSwing"]={2,9,1,-551745024},
 ["wp07.cStab1"]={2,10,1,1940934784},
 ["wp07.cStab2"]={2,11,1,-789417920},
 ["wp07.cStab3"]={2,12,1,-1},
 ["wp07.cGuardStab1"]={2,13,5,1714223872},
 ["wp07.cGuardStab2"]={2,14,5,-1594437120},
 ["wp07.cGuardStab3"]={2,15,5,1115267328},
 ["wp07.cShoot"]={2,16,5,703375872},
 ["wp07.cShootOnlyFrontMove"]={2,17,1,703375872},
 ["wp07.cShootFrontUp"]={2,18,5,703375872},
 ["wp07.cShootUp"]={2,19,5,703375872},
 ["wp07.cChargeShoot"]={2,27,5,-43537492},
 ["wp07.cChargeShootFrontUp"]={2,28,5,-43537492},
 ["wp07.cChargeShootUp"]={2,29,5,-43537492},
 ["wp07.cFullBurst"]={2,30,5,-1677525760},
 ["wp07.cPileStab"]={2,31,1,1088001664},
 ["wp07.cRyuugekiStart"]={2,34,3,-26915160},
 ["wp07.cBulletFire"]={2,37,2,646080000},
 ["wp07.cBulletFireReload"]={2,38,2,372457152},
 ["wp07.cNoAmmo"]={2,39,5,-1},
 ["wp07.cNoAmmoReload.2.40"]={2,40,5,-2132440704},
 ["wp07.cNoAmmoReload.2.41"]={2,41,5,22934},
 ["wp07.cNoAmmoReload.2.42"]={2,42,5,20413},
 ["wp07.cNoAmmoReload.2.43"]={2,43,5,31085},
 ["wp07.cQuickReload.2.45"]={2,45,5,-1926268544},
 ["wp07.cQuickReload.2.46"]={2,46,5,20715},
 ["wp07.cQuickReload.2.47"]={2,47,5,629},
 ["wp07.cQuickReload.2.48"]={2,48,5,17754},
 ["wp07.cJumpStab"]={2,49,1,-1361289856},
 ["wp07.cJumpStabLand"]={2,50,5,-1361289856},
 ["wp07.cJumpSlash"]={2,51,1,452042176},
 ["wp07.cJumpSlashLand"]={2,52,5,452042176},
 ["wp08.cWpMoveOn"]={1,1,1,143967248},
 ["wp08.cWpSpOn"]={1,2,1,-1084801536},
 ["wp08.cWpMoveSpOn"]={1,3,1,-1084801536},
 ["wp08.cWpFlyOn"]={1,4,1,1303505024},
 ["wp08.cWpFlySpOn"]={1,5,1,318547904},
 ["wp08.cPorterRideDismountAttackLand"]={1,163,5,10498},
 ["wp08.cAxeVSlash"]={2,2,1,143967248},
 ["wp08.cAxeSSlash"]={2,3,1,1338690432},
 ["wp08.cAxeRecoverySlash"]={2,4,1,372106112},
 ["wp08.cAxeUSlash"]={2,5,1,-128645088},
 ["wp08.cAxeParryCloseMove"]={2,9,5,-1897889664},
 ["wp08.cAxeParryFinishSlash"]={2,10,1,166716544},
 ["wp08.cAxeParryFinishSlashToSword"]={2,11,1,1659893248},
 ["wp08.cAxeDashSlash"]={2,12,1,1711220352},
 ["wp08.cAxeDashStab"]={2,13,1,-1194476416},
 ["wp08.cAxeBackSlash"]={2,14,5,1185187840},
 ["wp08.cAxeDempsey"]={2,15,1,-1140363264},
 ["wp08.cAxeDempseyEnd"]={2,16,5,366492192},
 ["wp08.cAxeDempseyExSlash"]={2,17,1,-255976208},
 ["wp08.cAxeDempseyFinish"]={2,18,1,-1972073600},
 ["wp08.cAxeToSwordVSlash"]={2,19,1,-1209716864},
 ["wp08.cAxeToSwordVSlashMove"]={2,20,1,-1209716864},
 ["wp08.cAxeToSwordDoubleSlash"]={2,21,1,-1887083904},
 ["wp08.cAxeStepUpToSlash"]={2,23,1,143967248},
 ["wp08.cSwordVSlashNoMove"]={2,24,1,-1084801536},
 ["wp08.cSwordVSlash"]={2,25,5,-1084801536},
 ["wp08.cSwordUSlashRight"]={2,26,5,-553980096},
 ["wp08.cSwordUSlashLeft"]={2,27,5,1855746432},
 ["wp08.cSwordDoubleSlash"]={2,28,1,150431184},
 ["wp08.cSwordIdleToDoubleSlash"]={2,29,1,150431184},
 ["wp08.cSwordSpinSlash"]={2,30,1,-1737891328},
 ["wp08.cSwordCounterSlash"]={2,31,1,-1381817088},
 ["wp08.cSwordCounterSlashSuccess"]={2,32,5,751151936},
 ["wp08.cSwordStepUpToSlash"]={2,33,1,-1084801536},
 ["wp08.cSwordDischargeStab"]={2,34,1,-28020688},
 ["wp08.cSwordDischargeStabShort"]={2,35,5,-28020688},
 ["wp08.cSwordToAxeSSlash"]={2,47,1,-210718064},
 ["wp08.cSwordToAxeDoubleSlash"]={2,48,1,1658039040},
 ["wp08.cSwordToAxeBackSlash"]={2,49,5,888503808},
 ["wp08.cSwordToAxeForwardSlash"]={2,50,1,-210718064},
 ["wp08.cSwordToAxeForwardSlashFromDodge"]={2,51,1,-210718064},
 ["wp08.cSwordToAxeForwardVSlash"]={2,52,1,-977580416},
 ["wp08.cSwordToAxeStepUpToSlash"]={2,53,5,-210718064},
 ["wp08.cSwordDodgeFront"]={2,55,5,2050047744},
 ["wp08.cSwordDodgeBack"]={2,56,5,2050047744},
 ["wp08.cSwordDodgeLeft"]={2,57,5,2050047744},
 ["wp08.cSwordDodgeRight"]={2,58,5,2050047744},
 ["wp08.cAxeJumpSlash"]={2,62,1,1303505024},
 ["wp08.cAxeJumpSlashLand"]={2,63,5,457933280},
 ["wp08.cAxeSlidingJumpSlashLand"]={2,64,5,25998},
 ["wp08.cSwordJumpSlash"]={2,65,1,-1864425472},
 ["wp08.cSwordJumpSlashLand"]={2,66,5,1040853504},
 ["wp08.cSwordJumpDischargeStab"]={2,67,1,-1719602816},
 ["wp09.cWpMoveOn"]={1,1,1,-324722336},
 ["wp09.cWpSpOn"]={1,2,1,-731771264},
 ["wp09.cWpMoveSpOn"]={1,3,1,-731771264},
 ["wp09.cWpFlyOn"]={1,4,1,486902624},
 ["wp09.cWpFlySpOn"]={1,5,1,-1029383232},
 ["wp09.cDodge"]={1,19,1,-2059700608},
 ["wp09.cDodgeFront"]={1,20,5,-2059700608},
 ["wp09.cDodgeBack"]={1,21,5,-2059700608},
 ["wp09.cDodgeLeft"]={1,22,5,262500016},
 ["wp09.cDodgeRight"]={1,23,5,262500016},
 ["wp09.cGuard"]={1,141,2,-888161664},
 ["wp09.cSwordSlash1"]={2,0,1,-584458432},
 ["wp09.cSwordSlash2"]={2,1,1,530797824},
 ["wp09.cSwordDashSlash"]={2,2,1,-324722336},
 ["wp09.cSwordRoundSlash"]={2,3,1,1314887424},
 ["wp09.cSwordDoubleSlashCharge"]={2,4,1,-268644672},
 ["wp09.cSwordDoubleSlash"]={2,5,1,1630431488},
 ["wp09.cSwordDoubleSlashFail"]={2,6,1,1775176320},
 ["wp09.cSwordShieldAttack"]={2,7,1,-406475264},
 ["wp09.cSwordEnergyCharge"]={2,8,5,327145088},
 ["wp09.cSwordEnergyChargeFail"]={2,9,5,327145088},
 ["wp09.cSwordEnhanceShiled"]={2,10,1,-1699645312},
 ["wp09.cSwordEnergySlashCharge"]={2,11,5,466667072},
 ["wp09.cSwordEnergySlash"]={2,12,1,-296247648},
 ["wp09.cSwordMoveSlash"]={2,13,5,869165568},
 ["wp09.cAxeDSlash"]={2,25,1,441448704},
 ["wp09.cAxeBackSlash"]={2,26,5,1907177728},
 ["wp09.cAxeLeftSlash"]={2,27,5,2109388160},
 ["wp09.cAxeRightSlash"]={2,28,5,2109388160},
 ["wp09.cAxeUSlash"]={2,29,1,-2127622656},
 ["wp09.cAxeVSlash"]={2,30,1,1581908864},
 ["wp09.cAxeSSlash"]={2,31,1,-1014608640},
 ["wp09.cAxeAttributeSlash1"]={2,32,1,794588032},
 ["wp09.cAxeAttributeSlash1Front"]={2,33,1,181561280},
 ["wp09.cAxeAttributeSlash2"]={2,34,1,-1440144640},
 ["wp09.cAxeDischargeStart.2.35"]={2,35,1,-1889821952},
 ["wp09.cAxeDischargeSlash"]={2,36,1,1635818112},
 ["wp09.cAxeDischargeSlash2"]={2,37,1,1126951936},
 ["wp09.cAxeFinishDischargeSlash"]={2,38,1,266499504},
 ["wp09.cAxeDischargeStart.2.39"]={2,39,1,-853937984},
 ["wp09.cAxeSuperDischargeSlash"]={2,40,1,2057398656},
 ["wp09.cAxeEnhanceAttack"]={2,41,1,-1536274816},
 ["wp09.cChangeSwordToAxeAttack"]={2,42,1,-1598306688},
 ["wp09.cChangeAxeToSwordAttack"]={2,43,1,2051596032},
 ["wp09.cAxeDischargeCancelToSwordAttack"]={2,44,1,-1288729984},
 ["wp09.cSwordJumpSlash"]={2,45,1,486902624},
 ["wp09.cAxeJumpSlash"]={2,46,1,143085280},
 ["wp09.cSwordJumpSlashLand"]={2,47,5,937742400},
 ["wp09.cAxeJumpSlashLand"]={2,48,5,-1434258432},
 ["wp09.cSlidingSlash"]={2,58,1,79},
 ["wp09.cSwordAimSlash"]={2,62,1,1244106368},
 ["wp09.cAxeAimSlash"]={2,63,1,1132826496},
 ["wp09.cAimSlashSpinHit"]={2,65,5,-869095232},
 ["wp10.cWpMoveOn"]={1,1,5,1401028864},
 ["wp10.cDodge"]={1,19,1,479776096},
 ["wp10.cBatonUSlash"]={2,0,1,-116916480},
 ["wp10.cBatonVSlash"]={2,1,1,-1983561600},
 ["wp10.cBatonWSlash"]={2,2,1,2014867968},
 ["wp10.cBatonSSlash"]={2,3,1,-2131028480},
 ["wp10.cBatonFinish"]={2,4,1,2066406784},
 ["wp10.cBatonUSlashSuper"]={2,5,1,378074688},
 ["wp10.cBatonVSlashSuper"]={2,6,1,-1722159104},
 ["wp10.cBatonWSlashSuper"]={2,7,1,45022504},
 ["wp10.cBatonFSlash"]={2,8,1,1401028864},
 ["wp10.cBatonBSlash"]={2,9,5,-1195963904},
 ["wp10.cBatonSSlashSuper"]={2,10,1,642398208},
 ["wp10.cBatonSpinSlashSuper"]={2,11,1,-587319424},
 ["wp10.cBatonUpSlashSuper"]={2,12,1,1212529024},
 ["wp10.cSelfJumpLand.2.14"]={2,14,5,1231617920},
 ["wp10.cBatonMoveAttackNoCombo.2.15"]={2,15,1,-448700960},
 ["wp10.cBatonMoveAttackNoCombo.2.16"]={2,16,1,-448700960},
 ["wp10.cBatonMoveAttack.2.17"]={2,17,5,-448700960},
 ["wp10.cBatonMoveAttack.2.18"]={2,18,5,-448700960},
 ["wp10.cBatonMoveAttack2.2.19"]={2,19,5,461101504},
 ["wp10.cBatonMoveAttack2.2.20"]={2,20,5,461101504},
 ["wp10.cHoldAttack"]={2,21,2,-851556800},
 ["wp10.cHoldAttackSuper"]={2,22,2,-922212864},
 ["wp10.cBatonMarkingAir"]={2,32,2,289965312},
 ["wp10.cBatonMarkingAirLanding"]={2,33,5,1195924096},
 ["wp10.cSelfJumpNoCombo"]={2,34,1,-1303595904},
 ["wp10.cSelfJumpLand.2.36"]={2,36,5,1231617920},
 ["wp10.cBatonJSlashLand"]={2,46,5,-447622464},
 ["wp10.cBatonJMoveSlashLand"]={2,49,5,341413600},
 ["wp10.cBatonJDiveAttackLand"]={2,51,5,-295633312},
 ["wp10.cBatonJDiveAttackLandSuper"]={2,52,5,1656416768},
 ["wp11.cDodge"]={1,19,2,1424716672},
 ["wp11.cDodgeBack"]={1,21,5,1424716672},
 ["wp11.cChargeStep"]={2,8,2,1920365056},
 ["wp11.cJumpSlash"]={2,21,2,-2064852096},
 ["wp11.cJumpCharge"]={2,23,2,1505821696},
 ["wp12.cDodge"]={1,19,1,-59616120},
 ["wp12.cDodgeFront"]={1,20,5,-59616120},
 ["wp12.cDodgeBack"]={1,21,5,-59616120},
 ["wp12.cDodgeLeft"]={1,22,5,-59616120},
 ["wp12.cDodgeRight"]={1,23,5,-59616120},
 ["wp12.cPorterDismountJumpOff"]={1,161,1,1249875840},
 ["wp12.cShootMiddleFly"]={2,4,1,2133542528},
 ["wp12.cShootHighFly"]={2,5,1,2133542528},
 ["wp12.cShootTripleFly"]={2,6,1,2133542528},
 ["wp12.cStepDodgeFront"]={2,8,1,1424290944},
 ["wp13.cDodge"]={1,19,1,1852918144},
 ["wp13.cShootMiddleFly"]={2,29,1,1622759808},
 ["wp13.cShootHighFly"]={2,30,1,1622759808},
 ["wp13.cShootWeakPointShotFry"]={2,31,1,709347648},
 ["wp13.cShootRapidFly"]={2,32,1,1622759808},
 ["wp13.cStepDodgeFront.2.45"]={2,45,1,124317424},
 ["wp13.cStepDodgeFront.2.46"]={2,46,5,124317424},
 ["wp13.cStepDodgeBack"]={2,47,5,124317424},
 ["wp13.cStepDodgeLeft"]={2,48,5,124317424},
 ["wp13.cStepDodgeRight"]={2,49,5,124317424},
}
-- Moves discovered during a previous opt-in session are matched again against
-- the game-supplied class, guide ID and turn mode before a selection is used.
for w,r in pairs(catalog.weapons) do
 if type(w)=="string" and w:match("^wp%d%d$") and type(r)=="table" and type(r.actors)=="table" then
  for k,v in pairs(r.actors) do
   if type(k)=="string" and k:match("^"..w.."%.c[%w_]+$") and type(v)=="table" and not registry[k]
      and type(v.mode)=="number" and v.mode>=1 and v.mode<=6 and type(v.id)=="number" then
     registry[k]={0,0,v.mode,v.id}
   end
  end
 end
end
local slots={}
for key,meta in pairs(registry) do
 local short=key:match("^(wp%d%d%.c[%w_]+)%.")
 if short then
  slots[short]=slots[short] or {}
  table.insert(slots[short],{cat=meta[1],idx=meta[2],name=key})
 end
end
local errors={}
local function issue(key,msg)
 if not errors[key] then errors[key]=true;log.warn("[WIM turns] "..key.." "..tostring(msg)) end
end
local function guarded(key,fn,...)
 local ok,ret=pcall(fn,...)
 if ok then return ret end
 issue(key,ret)
end
local function weapon(w)
 if type(w)=="number" and w>=0 and w<14 then return string.format("wp%02d",w) end
end
local function localPlayer()
 local pm=sdk.get_managed_singleton("app.PlayerManager")
 local pl=pm and pm:call("getMasterPlayer")
 return pl and pl:call("get_Character")
end
local function actionKey(a,s)
 local w,c=a:get_type_definition():get_full_name():match("^app%.Wp(%d%d)Action%.(c[%w_]+)$")
 if w and s=="wp"..w then return s.."."..c end
end
local function localRows(s)
 local r=catalog.weapons[s]
 if type(r)~="table" then r={};catalog.weapons[s]=r end
 for _,k in ipairs({"names","chords","peaks","actors"}) do if type(r[k])~="table" then r[k]={} end end
 return r
end
local msg=sdk.find_type_definition("via.gui.message"):get_method("get(System.Guid)")
local function captureName(r,id,guid)
 if not id or not guid or not msg then return end
 local title=msg:call(nil,guid)
 local k=tostring(id)
 if type(title)=="string" and #title>0 and #title<240 and r.names[k]~=title then r.names[k]=title;dirty=true end
end
local function num(v)
 if type(v)=="number" then return v end
 return v:get_field("value__")
end
local function chord(v)
 local pads=v.PadKeys;local input=v.PadKeyInputTypes
 if not pads or not pads.get_size or v.MultiInputType~=0 then return end
 local keys={}
 for j=0,math.min(2,pads:get_size()-1) do
  local k=num(pads[j])
  if k and k>=0 and k<(beta and 86 or 76) then
   local how=input and input.get_size and j<input:get_size() and num(input[j]) or 0
   if how~=0 and how~=1 then return end
   keys[#keys+1]=(how==1 and "h" or "")..tostring(k)
  end
 end
 if #keys>0 then
  if v.LStickType and v.LStickType>=0 and v.LStickType<=4 then table.insert(keys,1,"L"..v.LStickType) end
  return table.concat(keys,"+")
 end
end
local function observe(g)
 local p=g and g:call("get_CurrentActionGuideParam")
 if not p or weapon(p.WeaponType)~=wp or p.ActionGuideID==guideID then return end
 guideID=p.ActionGuideID
 local r=localRows(wp)
 captureName(r,guideID,p.ActionName)
 local a=p.TransitionActionParams
 if a and a.get_size then
  for i=0,math.min(47,a:get_size()-1) do
   local v=a[i]
   if v and v.ParamType==p.WeaponType+1 then
    captureName(r,v.ActionGuideID,v.ActionName)
    local keys=chord(v);local k=tostring(v.ActionGuideID)
    if keys and r.chords[k]~=keys then r.chords[k]=keys;dirty=true end
   end
  end
 end
end

local function save()
 if dirty then json.dump_file(cacheFile,catalog);dirty=false end
end
local function yaw(h)
 local q=h:call("get_GameObject"):call("get_Transform"):call("get_Rotation")
 return math.deg(math.atan(2*(q.w*q.y+q.x*q.z),1-2*(q.y*q.y+q.x*q.x)))
end
local function delta(x,y) return math.abs((x-y+180)%360-180) end
local sample=nil
local function measure(h)
 local r=sample
 if not r then return end
 sample=nil
 -- Record an observed lower bound only if a single ordinary input really
 -- reached its requested direction, before the continuation could start.
 if h~=r.h or frame-r.start~=1 or h:call("get_BaseActionController"):call("get_CurrentAction")~=r.a then return end
 local result=yaw(h)
 local angle=math.floor(delta(result,r.from))
 if angle>0 and delta(result,r.to)<3 then
  local t=localRows(r.wp).peaks
  if angle>(tonumber(t[r.key]) or 0) then t[r.key]=angle;dirty=true end
 end
end
local function guide()
 local m=sdk.get_managed_singleton("app.GUIManager")
 return m and m:call("get_ActionGuide")
end
local checked={}
local function invalidate(reason)
 local r=active
 active=nil
 if r and r.trace and not checked[r.key] then
  checked[r.key]=true
  log.info("[WIM turns] training "..r.key.." "..r.pct.."% duration="..(frame-r.start).." updates="..r.updates.." end="..(reason or "cancel"))
 end
end
local poll,nextPoll=nil,0
local function update()
 frame=frame+1
 if frame%10==0 and os.clock()>=nextPoll then nextPoll=os.clock()+.6;guarded("poll",poll) end
 if not learn and not next(enabled) then return end
 if frame%12==1 or active or sample then
  local h=localPlayer()
  local s=h and weapon(h:call("get_WeaponType"))
  if h~=master or s~=wp then
   invalidate();master=h;wp=s;guideID=nil;sample=nil
  end
  if active and h:call("get_BaseActionController"):call("get_CurrentAction")~=active.a then invalidate("action") end
  if sample then guarded("measure",measure,h) end
 end
 if frame%60==0 then guarded("catalog",save) end
 if not master or not wp then return end
 if learn and frame%8==0 then local g=guide();if g and g._IsTrainingArea then guarded("guide",observe,g) end end
end
re.on_pre_application_entry("UpdateBehavior",function()
 local ok,err=pcall(update)
 if not ok then invalidate();sample=nil;master=nil;wp=nil;issue("update",err) end
end)
re.on_script_reset(function() invalidate();guarded("catalog",save) end)

-- Only these two booleans on the current action argument are scoped. The
-- post-hook restores both before returning to the rest of the game.
local function scope(a)
 local arg=a:call("get_ActionArg")
 if not arg then return end
 local st=thread.get_hook_storage()
 st.ia=arg:call("get_IsAim");st.attack=arg:call("get_IsAimAttack")
 st.arg=arg
 if st.ia then arg:call("set_IsAim",false) end
 if st.attack then arg:call("set_IsAimAttack",false) end
end
local function restore(v)
 local st=thread.get_hook_storage()
 if st.arg then
  if st.ia then guarded("aim",function()st.arg:call("set_IsAim",true)end) end
  if st.attack then guarded("attack",function()st.arg:call("set_IsAimAttack",true)end) end
  st.arg=nil
 end
 return v
end
local function begin(h,a)
 invalidate();sample=nil
 local s=weapon(h:call("get_WeaponType"))
 if not s or s~=wp or (not enabled[s] and not learn) then return end
 local key=actionKey(a,s)
 if not key then return end
 local indices=slots[key]
 if indices and #indices>1 then
  local ctrl=h:call("get_BaseActionController")
  key=nil
  for _,id in ipairs(indices) do
   if ctrl:call("getAction(System.Int32,System.Int32)",id.cat,id.idx)==a then key=id.name;break end
  end
  if not key then return end
 end
 local si=a:call("get_StartTurnInfo")
 local mode=si and si:call("get_StartTurnType") or 0
 local meta=registry[key]
 if mode<1 or mode>6 then return end
 local id=a:call("get_ActionGuideID")
 local train=false
 if learn then
  local g=guide()
  train=g and g._IsTrainingArea==true
  if not meta and train and type(id)=="number" then
   local r=localRows(s)
   local t=si:call("get_TurnParam")
   local combo=t and t:call("get_ComboTurnParam")
   r.actors[key]={id=id,mode=mode,idx=0,cat=0,deg=combo and combo:call("get_TurnMaxDeg") or -1}
   dirty=true;meta={0,0,mode,id};registry[key]=meta
  end
 end
 if not meta or meta[3]~=mode or meta[4]~=id or not train and not seen[key] then return end
 local c=a:call("get_CommandResult")
 if not c or c:call("get_LStickMagnitude")<.22 or not c:call("get_IsEnableInputWorldDir") then return end
 local d=c:call("get_ActionInputWorldDir")
 if not d or d.x*d.x+d.z*d.z<.01 then return end
 local g=guide()
 if not g then return end
 if not g:call("get_IsPlayerAim") then
  if train then sample={h=h,a=a,wp=s,start=frame,key=key,from=yaw(h),to=math.deg(math.atan(d.x,d.z))} end
  return
 end
 local percent=prefs[key]
 if not seen[key] or type(percent)~="number" or percent<=0 or percent>100 then return end
 if not a:call("get_ActionArg") or a:call("get_Chara")~=h then return end
 active={h=h,a=a,key=key,pct=percent,start=frame,updates=0,trace=g._IsTrainingArea==true}
 scope(a)
end
local function advance(a,enter)
 local r=active
 if not r or r.a~=a then return end
 if not enter then r.updates=r.updates+1 end
 if not enter and r.pct<100 then
  local layers=a:call("get_CharaMot"):call("get_Layer")
  local layer=layers and layers:call("get_Count")>0 and layers:call("get_Item",0)
  if not layer then invalidate();return end
  local id=layer:call("get_MotionID")
  local f=layer:call("get_Frame")
  local duration=layer:call("get_EndFrame")
  if duration<=0 or (r.clip and (r.clip~=id or f<r.last-1)) then invalidate("clip");return end
  if f*100>=duration*r.pct then invalidate("percent");return end
  r.clip=id;r.last=f
 end
 -- Two tested LS actions perform their own per-update turn calculation.
 -- Other actions retain all other command handling, including followups.
 if r.key=="wp03.cIaiWpOff" or r.key=="wp03.cMikiriSlash" then scope(a) end
end
local function guard(fn,...)
 local ok,v=pcall(fn,...)
 if not ok then invalidate();issue("turn",v) else return v end
end
local function track(t,name)
 local m=t:get_method(name)
 local parent=t
 while not m do
  parent=parent:get_parent_type()
  if not parent then return false end
  m=parent:get_method(name)
 end
 if seen[m] then return true end
 sdk.hook(m,function(args)
   if not active then return end
   local a=sdk.to_managed_object(args[2])
   if active.a~=a then return end
   if name=="doExit" then invalidate("exit");return end
   guard(advance,a,name=="doEnter")
 end,restore)
 seen[m]=true
 return true
end
local function hookOnce(method,pre,post)
 assert(method,"method unavailable")
 if not seen[method] then sdk.hook(method,pre,post);seen[method]=true end
end
local function install(wanted)
 local hunter=sdk.find_type_definition("app.HunterCharacter")
 local count=0
 for k,p in pairs(wanted) do
  if type(k)=="string" and type(p)=="number" and p>0 and p<=100 then
   local w,c=k:match("^wp(%d%d)%.(c[%w_]+)")
   if w and tonumber(w)<14 and registry[k] then
    local t=sdk.find_type_definition("app.Wp"..w.."Action."..c)
    if not seen[k] and t and track(t,"doUpdate") and track(t,"doExit") then
     if k=="wp03.cIaiWpOff" or k=="wp03.cMikiriSlash" then track(t,"doEnter") end
     seen[k]=true
    end
   end
   assert(seen[k],"unavailable move "..k)
   count=count+1
  end
 end
 if count>0 then
  hookOnce(hunter:get_method("isEnableAimTurn"),function(args)
    if active and sdk.to_managed_object(args[2])==active.h then thread.get_hook_storage().mask=true end
  end,function(v)
    if thread.get_hook_storage().mask then return sdk.to_ptr(0) end
    return v
  end)
  for _,method in ipairs({"rotateAimTurnLook","rotateAimTurnLook_WpOffset"}) do
   hookOnce(hunter:get_method(method),function(args)
    if active and sdk.to_managed_object(args[2])==active.h then return sdk.PreHookResult.SKIP_ORIGINAL end
   end,function(v)return v end)
  end
 end
 hookOnce(hunter:get_method("beginActionStartTurn"),function(args)
  if master and sdk.to_managed_object(args[2])==master then guard(begin,master,sdk.to_managed_object(args[3])) end
 end,restore)
 log.info("[WIM turns] loaded "..count.." selections")
end
local revision
local function apply(c)
 local want=c.enabled==true and type(c.turns)=="table" and c.turns or {}
 local record=c.enabled==true and c.learnTurns==true
 local groups={}
 for k,p in pairs(want) do
  if type(p)=="number" and p>0 and p<=100 then groups[k:sub(1,4)]=true end
 end
 if record or next(groups) then install(want) end
 if learn and not record then guarded("catalog",save);sample=nil;guideID=nil end
 -- Percentage edits apply to the next start. A disabled selection stops immediately.
 if active and (not want[active.key] or want[active.key]<=0) then invalidate("disabled") end
 prefs,learn,enabled=want,record,groups
 if not next(groups) and not learn then master=nil;wp=nil;sample=nil end
end
local function accept(c)
 local success,err=pcall(apply,c)
 if not success then issue("install",err) end
 revision=c.revision
 if revision then
  local result={revision=revision,edition=edition,state=success and (c.enabled and "active" or "off") or "error"}
  if not success then result.note=tostring(err) end
  pcall(json.dump_file,base..".turns.status.json",result)
 end
end
poll=function()
 local c=load(base..".json")
 if type(c.revision)~="string" or revision==c.revision or (c.edition or "Wilds")~=edition then return end
 -- Wait for the matching input-table readback before enabling new selections.
 local report=load(base..".status.json")
 if report.revision~=c.revision or report.rejectedRevision==c.revision or report.edition~=edition then return end
 if report.state=="active" or report.state=="check_icons" or report.state=="off" then accept(c) end
end
accept(cfg)
