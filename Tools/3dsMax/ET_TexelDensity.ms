-- ET Texel Density Tool (spec 049)
-- 사용법: Scripting > Run Script 로 이 파일을 실행하거나 뷰포트에 끌어다 놓는다.
-- 대상: 베이스 오브젝트가 Editable Poly 인 오브젝트

global ETTD_Core
global ETTD_Rollout

struct ETTD_CoreStruct
(
	-- 마지막 전체 측정 밀도 (px/m)
	lastDensity = 0.0,

	/*
	 * 시스템 단위로 표현한 1m 길이를 반환한다.
	 * 입력값은 없으며, 면적을 m 단위로 바꾸는 데 사용한다.
	 */
	fn GetMeterLength =
	(
		units.decodeValue "1m"
	),

	/*
	 * 오브젝트가 이 도구로 처리 가능한지 검사한다.
	 * obj와 channel을 사용하며, 가능하면 undefined, 불가능하면 사유 문자열을 반환한다.
	 */
	fn GetSkipReason obj channel =
	(
		if not (isKindOf obj GeometryClass) then return "지오메트리 아님"
		if classOf obj.baseObject != Editable_Poly then return "Editable Poly 아님"
		for m in obj.modifiers do
		(
			if classOf m == Unwrap_UVW or classOf m == Uvwmap then return "Unwrap UVW/UVW Map 모디파이어 있음"
		)
		if not (polyop.getMapSupport obj.baseObject channel) then return ("맵 채널 " + channel as string + " 없음")
		undefined
	),

	/*
	 * 측정과 적용 대상 면을 수집한다.
	 * obj와 selectedOnly를 사용하며, 선택 면이 없으면 전체 면 BitArray를 반환한다.
	 */
	fn GetTargetFaces obj selectedOnly =
	(
		local poly = obj.baseObject
		local faces = #{1..(polyop.getNumFaces poly)}
		if selectedOnly do
		(
			local sel = polyop.getFaceSelection poly
			if not sel.isEmpty do faces = sel
		)
		faces
	),

	/*
	 * 3D 다각형의 면적을 Newell 방식으로 계산한다.
	 * points 배열을 사용하며, 면적 값을 반환한다.
	 */
	fn GetPolygonArea3D points =
	(
		local normalSum = [0, 0, 0]
		local origin = points[1]
		local count = points.count
		for i = 1 to count do
		(
			local nextIndex = if i == count then 1 else i + 1
			normalSum += cross (points[i] - origin) (points[nextIndex] - origin)
		)
		(length normalSum) * 0.5
	),

	/*
	 * UV 다각형의 면적을 신발끈 공식으로 계산한다.
	 * points 배열을 사용하며, UV 0~1 공간 기준 면적을 반환한다.
	 */
	fn GetPolygonAreaUV points =
	(
		local sum = 0.0
		local count = points.count
		for i = 1 to count do
		(
			local nextIndex = if i == count then 1 else i + 1
			sum += points[i].x * points[nextIndex].y - points[nextIndex].x * points[i].y
		)
		(abs sum) * 0.5
	),

	/*
	 * 면 묶음의 월드 면적(m2)과 UV 픽셀 면적을 합산한다.
	 * obj, channel, faces, texWidth, texHeight를 사용하며, #(월드 면적, UV 픽셀 면적)을 반환한다.
	 */
	fn MeasureFaces obj channel faces texWidth texHeight =
	(
		local poly = obj.baseObject
		local meter = GetMeterLength()
		local geoArea = 0.0
		local uvArea = 0.0
		for f in faces do
		(
			local vertIds = polyop.getFaceVerts poly f
			local mapIds = polyop.getMapFace poly channel f
			local geoPoints = in coordsys world (for v in vertIds collect (polyop.getVert poly v node:obj))
			local uvPoints = for m in mapIds collect (polyop.getMapVert poly channel m)
			geoArea += (GetPolygonArea3D geoPoints) / (meter * meter)
			uvArea += GetPolygonAreaUV uvPoints
		)
		#(geoArea, uvArea * texWidth * texHeight)
	),

	/*
	 * 월드 면적과 UV 픽셀 면적으로 텍셀 밀도를 계산한다.
	 * areas 배열을 사용하며, px/m 밀도를 반환하고 계산할 수 없으면 0을 반환한다.
	 */
	fn GetDensity areas =
	(
		if areas[1] <= 0.0 or areas[2] <= 0.0 then 0.0 else sqrt (areas[2] / areas[1])
	),

	/*
	 * 유니온 파인드 배열에서 루트 인덱스를 찾는다.
	 * parents와 index를 사용하며, 경로를 압축하고 루트 인덱스를 반환한다.
	 */
	fn FindRoot parents index =
	(
		while parents[index] != index do
		(
			parents[index] = parents[parents[index]]
			index = parents[index]
		)
		index
	),

	/*
	 * 대상 면을 UV 정점 공유 기준으로 UV 요소별 그룹으로 나눈다.
	 * obj, channel, faces를 사용하며, 면 BitArray 배열을 반환한다.
	 */
	fn GetUVElements obj channel faces =
	(
		local poly = obj.baseObject
		local parents = for i = 1 to (polyop.getNumMapVerts poly channel) collect i

		-- 같은 면의 UV 정점은 모두 같은 요소로 묶는다.
		for f in faces do
		(
			local mapIds = polyop.getMapFace poly channel f
			local rootA = FindRoot parents mapIds[1]
			for k = 2 to mapIds.count do
			(
				local rootB = FindRoot parents mapIds[k]
				if rootA != rootB do parents[rootB] = rootA
			)
		)

		local rootKeys = #()
		local groups = #()
		for f in faces do
		(
			local root = FindRoot parents (polyop.getMapFace poly channel f)[1]
			local groupIndex = findItem rootKeys root
			if groupIndex == 0 then
			(
				append rootKeys root
				append groups #{f}
			)
			else
			(
				groups[groupIndex][f] = true
			)
		)
		groups
	),

	/*
	 * 면 묶음의 UV를 바운딩 박스 중심 기준으로 스케일한다.
	 * obj, channel, faces, scaleFactor를 사용하며, 해당 UV 정점 위치를 변경한다.
	 */
	fn ScaleFacesUV obj channel faces scaleFactor =
	(
		local poly = obj.baseObject
		local mapVerts = #{}
		for f in faces do
		(
			for m in (polyop.getMapFace poly channel f) do mapVerts[m] = true
		)

		local minPoint = [1e9, 1e9, 0]
		local maxPoint = [-1e9, -1e9, 0]
		for m in mapVerts do
		(
			local uv = polyop.getMapVert poly channel m
			minPoint.x = amin minPoint.x uv.x
			minPoint.y = amin minPoint.y uv.y
			maxPoint.x = amax maxPoint.x uv.x
			maxPoint.y = amax maxPoint.y uv.y
		)
		local center = (minPoint + maxPoint) * 0.5

		-- W 좌표는 유지하고 U, V만 스케일한다.
		for m in mapVerts do
		(
			local uv = polyop.getMapVert poly channel m
			local newUV = [center.x + (uv.x - center.x) * scaleFactor, center.y + (uv.y - center.y) * scaleFactor, uv.z]
			polyop.setMapVert poly channel m newUV
		)
	),

	/*
	 * 선택한 오브젝트들의 텍셀 밀도를 측정한다.
	 * objs, channel, selectedOnly, 텍스처 크기, unitScale, unitName을 사용하며, 결과 문자열 배열을 반환하고 lastDensity를 갱신한다.
	 */
	fn MeasureSelection objs channel selectedOnly texWidth texHeight unitScale unitName =
	(
		local lines = #()
		local totalGeo = 0.0
		local totalUV = 0.0
		for obj in objs do
		(
			local reason = GetSkipReason obj channel
			if reason != undefined then
			(
				append lines (obj.name + " : 건너뜀 (" + reason + ")")
			)
			else
			(
				local areas = MeasureFaces obj channel (GetTargetFaces obj selectedOnly) texWidth texHeight
				totalGeo += areas[1]
				totalUV += areas[2]
				append lines (obj.name + " : " + (formattedPrint ((GetDensity areas) / unitScale) format:".2f") + " " + unitName)
			)
		)
		lastDensity = GetDensity #(totalGeo, totalUV)
		insertItem ("전체 : " + (formattedPrint (lastDensity / unitScale) format:".2f") + " " + unitName) lines 1
		lines
	),

	/*
	 * 선택한 오브젝트들의 UV를 목표 밀도에 맞게 스케일한다.
	 * objs, channel, targetDensity(px/m), selectedOnly, perElement, 텍스처 크기를 사용하며, 결과 문자열 배열을 반환한다.
	 */
	fn ApplySelection objs channel targetDensity selectedOnly perElement texWidth texHeight =
	(
		local lines = #()
		undo "ET Set Texel Density" on
		(
			for obj in objs do
			(
				local reason = GetSkipReason obj channel
				if reason != undefined then
				(
					append lines (obj.name + " : 건너뜀 (" + reason + ")")
				)
				else
				(
					local faces = GetTargetFaces obj selectedOnly
					local groups = if perElement then GetUVElements obj channel faces else #(faces)
					local appliedCount = 0
					for g in groups do
					(
						local density = GetDensity (MeasureFaces obj channel g texWidth texHeight)
						if density > 0.0 do
						(
							ScaleFacesUV obj channel g (targetDensity / density)
							appliedCount += 1
						)
					)
					append lines (obj.name + " : " + appliedCount as string + "/" + groups.count as string + " 그룹 적용")
				)
			)
		)
		redrawViews()
		lines
	)
)

ETTD_Core = ETTD_CoreStruct()

try (destroyDialog ETTD_Rollout) catch ()

rollout ETTD_Rollout "ET Texel Density" width:280
(
	local sizeItems = #("128", "256", "512", "1024", "2048", "4096", "8192")

	group "목표"
	(
		spinner spnTarget "목표 밀도 " range:[0.001, 100000, 512] type:#float scale:1 fieldWidth:70 align:#right
		radioButtons rdoUnit "단위" labels:#("px/m", "px/cm") columns:2 default:1 align:#left
	)
	group "텍스처"
	(
		dropdownList ddlWidth "가로" items:sizeItems selection:4 width:110 across:2
		dropdownList ddlHeight "세로" items:sizeItems selection:4 width:110
		spinner spnChannel "맵 채널 " range:[1, 99, 1] type:#integer fieldWidth:40 align:#right
	)
	group "옵션"
	(
		checkbox chkSelectedFaces "선택 면만 (면 선택이 있을 때)" checked:true
		checkbox chkPerElement "UV 요소별 적용" checked:true
	)

	button btnMeasure "측정" width:84 across:3
	button btnPick "측정값을 목표로" width:84
	button btnApply "적용" width:84
	listBox lbxResult "결과" height:10

	/*
	 * 선택한 단위의 px/m 환산 배율을 반환한다.
	 * rdoUnit 상태를 사용하며, px/m이면 1, px/cm이면 100을 반환한다.
	 */
	fn GetUnitScale = (if rdoUnit.state == 1 then 1.0 else 100.0)

	/*
	 * 선택한 단위의 표시 이름을 반환한다.
	 * rdoUnit 상태를 사용하며, 단위 문자열을 반환한다.
	 */
	fn GetUnitName = (if rdoUnit.state == 1 then "px/m" else "px/cm")

	on btnMeasure pressed do
	(
		lbxResult.items = ETTD_Core.MeasureSelection (selection as array) spnChannel.value chkSelectedFaces.checked \
			(ddlWidth.selected as integer) (ddlHeight.selected as integer) (GetUnitScale()) (GetUnitName())
	)

	on btnPick pressed do
	(
		if ETTD_Core.lastDensity > 0.0 then spnTarget.value = ETTD_Core.lastDensity / (GetUnitScale())
		else messageBox "먼저 측정하세요." title:"ET Texel Density"
	)

	on btnApply pressed do
	(
		if selection.count == 0 then messageBox "오브젝트를 선택하세요." title:"ET Texel Density"
		else
		(
			lbxResult.items = ETTD_Core.ApplySelection (selection as array) spnChannel.value (spnTarget.value * (GetUnitScale())) \
				chkSelectedFaces.checked chkPerElement.checked (ddlWidth.selected as integer) (ddlHeight.selected as integer)
		)
	)
)

createDialog ETTD_Rollout
