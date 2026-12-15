package com.advaitagranthaah.reader.ui

import androidx.activity.compose.BackHandler
import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.animateRectAsState
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.tween
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.BlendMode
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.CompositingStrategy
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import kotlin.math.roundToInt

enum class TourTargetId {
    MENU,
    THEME,
    BOOKMARK,
    SEARCH,
    FILTERS,
    FIRST_BOOK
}

private data class TourStepSpec(
    val targetId: TourTargetId,
    val titleSa: String,
    val descSa: String,
    val titleEn: String,
    val descEn: String,
    val cornerRadiusDp: Float,
    val paddingDp: Float
)

private val tourSteps = listOf(
    TourStepSpec(
        targetId = TourTargetId.MENU,
        titleSa = "ग्रन्थ-विभागाः",
        descSa = "अत्र स्पृष्ट्वा प्रस्थानत्रयी, प्रकरणग्रन्थाः, स्तोत्राणि, इतरे ग्रन्थाः च इति चतुरः विभागान् पश्यतु।",
        titleEn = "Collections",
        descEn = "Tap here to browse Prasthanatrayi, Prakarana Granthas, Stotras and Other Granthas.",
        cornerRadiusDp = 22f,
        paddingDp = 4f
    ),
    TourStepSpec(
        targetId = TourTargetId.THEME,
        titleSa = "वर्ण-विन्यासः",
        descSa = "स्वतः, पत्रम्, शुक्लम्, रात्रिः च इति पठन-वर्णम् अत्र परिवर्तयतु।",
        titleEn = "Appearance",
        descEn = "Switch between Auto, Sepia, Light and Dark reading themes here.",
        cornerRadiusDp = 22f,
        paddingDp = 4f
    ),
    TourStepSpec(
        targetId = TourTargetId.BOOKMARK,
        titleSa = "चिह्नितानि",
        descSa = "रक्षितानि पठनानि श्लोकाः च अत्र एकस्मिन् स्थाने शीघ्रं द्रष्टुं शक्यन्ते।",
        titleEn = "Bookmarks",
        descEn = "Everything you bookmark while reading is collected here.",
        cornerRadiusDp = 22f,
        paddingDp = 4f
    ),
    TourStepSpec(
        targetId = TourTargetId.SEARCH,
        titleSa = "सर्वग्रन्थान्वेषणम्",
        descSa = "ग्रन्थनाम्ना, श्लोकपदेन, भाष्यशब्देन वा सर्वेषु ग्रन्थेषु शीघ्रम् अन्वेषणं करोतु।",
        titleEn = "Search every text",
        descEn = "Search all texts by book name, verse words or commentary words.",
        cornerRadiusDp = 14f,
        paddingDp = 4f
    ),
    TourStepSpec(
        targetId = TourTargetId.FILTERS,
        titleSa = "उपविभागाः",
        descSa = "एतैः विकल्पैः वर्तमान-विभागस्य ग्रन्थान् शीघ्रं वर्गीकरोतु।",
        titleEn = "Sub-sections",
        descEn = "These chips narrow the current collection quickly.",
        cornerRadiusDp = 12f,
        paddingDp = 5f
    ),
    TourStepSpec(
        targetId = TourTargetId.FIRST_BOOK,
        titleSa = "ग्रन्थ-चयनम्",
        descSa = "पठितुं कमपि ग्रन्थं स्पृशतु। अन्तः मूलम्, शङ्करभाष्यम्, आनन्दगिरिटीकादयश्च मिलन्ति।",
        titleEn = "Choose a text",
        descEn = "Tap a text to read. Inside you’ll find the moola, Shankara’s bhashya and the teekas.",
        cornerRadiusDp = 16f,
        paddingDp = 5f
    )
)

fun toDevanagariDigits(number: Int): String {
    val digits = charArrayOf('०', '१', '२', '३', '४', '५', '६', '७', '८', '९')
    return number.toString().map { ch ->
        if (ch in '0'..'9') digits[ch - '0'] else ch
    }.joinToString("")
}

@Composable
fun OnboardingTourOverlay(
    targets: Map<TourTargetId, Rect>,
    onFinish: () -> Unit
) {
    val activeSteps = remember(targets.keys.toSet()) {
        tourSteps.filter { targets.containsKey(it.targetId) }
    }
    if (activeSteps.isEmpty()) return
    val lang = LocalUiLanguage.current

    var stepIndex by remember { mutableIntStateOf(0) }
    val safeIndex = stepIndex.coerceIn(0, activeSteps.lastIndex)
    val currentStep = activeSteps[safeIndex]
    val rawTarget = targets[currentStep.targetId] ?: return

    val density = LocalDensity.current
    val padPx = with(density) { currentStep.paddingDp.dp.toPx() }
    val paddedTarget = Rect(
        left = rawTarget.left - padPx,
        top = rawTarget.top - padPx,
        right = rawTarget.right + padPx,
        bottom = rawTarget.bottom + padPx
    )

    val animatedTarget by animateRectAsState(
        targetValue = paddedTarget,
        animationSpec = tween(durationMillis = 300, easing = FastOutSlowInEasing),
        label = "spotlightRect"
    )

    val infiniteTransition = rememberInfiniteTransition(label = "spotlightPulse")
    val pulseProgress by infiniteTransition.animateFloat(
        initialValue = 0f,
        targetValue = 1f,
        animationSpec = infiniteRepeatable(
            animation = tween(durationMillis = 1600, easing = FastOutSlowInEasing),
            repeatMode = RepeatMode.Restart
        ),
        label = "pulseProgress"
    )

    var overlaySize by remember { mutableStateOf(IntSize.Zero) }
    var calloutSize by remember { mutableStateOf(IntSize.Zero) }

    val primaryColor = MaterialTheme.colorScheme.primary
    val surfaceColor = MaterialTheme.colorScheme.surface
    val onSurfaceColor = MaterialTheme.colorScheme.onSurface
    val onSurfaceVariantColor = MaterialTheme.colorScheme.onSurfaceVariant
    val primaryContainerColor = MaterialTheme.colorScheme.primaryContainer
    val onPrimaryContainerColor = MaterialTheme.colorScheme.onPrimaryContainer
    val outlineColor = MaterialTheme.colorScheme.outline

    fun advanceOrFinish() {
        if (safeIndex < activeSteps.lastIndex) {
            stepIndex = safeIndex + 1
        } else {
            onFinish()
        }
    }

    BackHandler(enabled = safeIndex > 0) {
        stepIndex = safeIndex - 1
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .onSizeChanged { overlaySize = it }
            .pointerInput(safeIndex, paddedTarget) {
                detectTapGestures { offset ->
                    val hitRect = paddedTarget.inflate(with(density) { 8.dp.toPx() })
                    if (hitRect.contains(offset)) {
                        advanceOrFinish()
                    }
                }
            }
    ) {
        val cornerPx = with(density) { currentStep.cornerRadiusDp.dp.toPx() }
        val strokePx = with(density) { 2.5.dp.toPx() }
        val pulseExpandPx = with(density) { (8.dp * pulseProgress).toPx() }
        val pulseStrokePx = with(density) { 2.dp.toPx() }

        Canvas(
            modifier = Modifier
                .fillMaxSize()
                .graphicsLayer { compositingStrategy = CompositingStrategy.Offscreen }
        ) {
            drawRect(color = Color.Black.copy(alpha = 0.74f))

            drawRoundRect(
                color = Color.Transparent,
                topLeft = animatedTarget.topLeft,
                size = animatedTarget.size,
                cornerRadius = CornerRadius(cornerPx, cornerPx),
                blendMode = BlendMode.Clear
            )

            drawRoundRect(
                color = primaryColor,
                topLeft = animatedTarget.topLeft,
                size = animatedTarget.size,
                cornerRadius = CornerRadius(cornerPx, cornerPx),
                style = Stroke(width = strokePx)
            )

            val pulseAlpha = (1f - pulseProgress) * 0.55f
            if (pulseAlpha > 0.01f) {
                drawRoundRect(
                    color = primaryColor.copy(alpha = pulseAlpha),
                    topLeft = Offset(
                        animatedTarget.left - pulseExpandPx,
                        animatedTarget.top - pulseExpandPx
                    ),
                    size = Size(
                        animatedTarget.width + pulseExpandPx * 2f,
                        animatedTarget.height + pulseExpandPx * 2f
                    ),
                    cornerRadius = CornerRadius(cornerPx + pulseExpandPx, cornerPx + pulseExpandPx),
                    style = Stroke(width = pulseStrokePx)
                )
            }
        }

        if (overlaySize.width > 0 && overlaySize.height > 0) {
            val sideMarginPx = with(density) { 16.dp.toPx() }
            val gapPx = with(density) { 14.dp.toPx() }
            val arrowHeightPx = with(density) { 9.dp.toPx() }
            val arrowHalfWidthPx = with(density) { 9.dp.toPx() }

            val estimatedCalloutHeight = if (calloutSize.height > 0) {
                calloutSize.height.toFloat()
            } else {
                with(density) { 215.dp.toPx() }
            }

            val spaceBelow = overlaySize.height - animatedTarget.bottom
            val placeBelow = spaceBelow >= estimatedCalloutHeight + gapPx + arrowHeightPx ||
                animatedTarget.top < overlaySize.height * 0.45f

            val rawTop = if (placeBelow) {
                animatedTarget.bottom + gapPx
            } else {
                animatedTarget.top - estimatedCalloutHeight - gapPx
            }
            val clampedTop = rawTop.coerceIn(
                sideMarginPx,
                (overlaySize.height - estimatedCalloutHeight - sideMarginPx).coerceAtLeast(sideMarginPx)
            )

            val cardWidthPx = (overlaySize.width - sideMarginPx * 2f).coerceAtLeast(100f)
            val targetCenterX = (animatedTarget.left + animatedTarget.right) / 2f
            val minArrowX = sideMarginPx + with(density) { 24.dp.toPx() }
            val maxArrowX = sideMarginPx + cardWidthPx - with(density) { 24.dp.toPx() }
            val arrowTipX = targetCenterX.coerceIn(minArrowX, maxArrowX)
            val localArrowCenterX = arrowTipX - sideMarginPx

            Column(
                modifier = Modifier
                    .offset { IntOffset(sideMarginPx.roundToInt(), clampedTop.roundToInt()) }
                    .width(with(density) { cardWidthPx.toDp() })
                    .onSizeChanged { calloutSize = it }
            ) {
                if (placeBelow) {
                    Canvas(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(9.dp)
                    ) {
                        val triangle = Path().apply {
                            moveTo(localArrowCenterX, 0f)
                            lineTo(localArrowCenterX + arrowHalfWidthPx, size.height)
                            lineTo(localArrowCenterX - arrowHalfWidthPx, size.height)
                            close()
                        }
                        drawPath(triangle, color = surfaceColor)
                        drawLine(
                            color = primaryColor,
                            start = Offset(localArrowCenterX - arrowHalfWidthPx, size.height),
                            end = Offset(localArrowCenterX, 0f),
                            strokeWidth = 1.5.dp.toPx()
                        )
                        drawLine(
                            color = primaryColor,
                            start = Offset(localArrowCenterX, 0f),
                            end = Offset(localArrowCenterX + arrowHalfWidthPx, size.height),
                            strokeWidth = 1.5.dp.toPx()
                        )
                    }
                }

                Surface(
                    shape = RoundedCornerShape(18.dp),
                    color = surfaceColor,
                    contentColor = onSurfaceColor,
                    border = BorderStroke(1.5.dp, primaryColor),
                    shadowElevation = 12.dp,
                    modifier = Modifier.fillMaxWidth()
                ) {
                    Column(modifier = Modifier.padding(16.dp)) {
                        Surface(
                            color = primaryContainerColor,
                            shape = RoundedCornerShape(50)
                        ) {
                            Text(
                                text = if (lang == UiLanguage.EN) "${safeIndex + 1} / ${activeSteps.size}"
                                else "${toDevanagariDigits(safeIndex + 1)} / ${toDevanagariDigits(activeSteps.size)}",
                                style = MaterialTheme.typography.labelMedium.copy(fontSize = 12.5.sp),
                                fontWeight = FontWeight.Bold,
                                color = onPrimaryContainerColor,
                                modifier = Modifier.padding(horizontal = 10.dp, vertical = 3.dp)
                            )
                        }

                        Spacer(Modifier.height(8.dp))

                        Text(
                            text = if (lang == UiLanguage.EN) currentStep.titleEn else currentStep.titleSa,
                            style = MaterialTheme.typography.titleMedium,
                            fontWeight = FontWeight.Bold,
                            color = primaryColor
                        )

                        Spacer(Modifier.height(6.dp))

                        Text(
                            text = if (lang == UiLanguage.EN) currentStep.descEn else currentStep.descSa,
                            style = MaterialTheme.typography.bodyMedium.copy(
                                fontSize = 14.5.sp,
                                lineHeight = 21.sp
                            ),
                            color = onSurfaceColor
                        )

                        Spacer(Modifier.height(10.dp))

                        Text(
                            text = t(lang, "प्रकाशितं स्थानं वा 'अग्रिमम्' स्पृशतु", "Tap the highlighted spot or Next"),
                            style = MaterialTheme.typography.bodySmall.copy(fontSize = 12.5.sp),
                            color = onSurfaceVariantColor
                        )

                        Spacer(Modifier.height(14.dp))

                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween,
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            TextButton(
                                onClick = onFinish,
                                contentPadding = PaddingValues(horizontal = 8.dp, vertical = 6.dp)
                            ) {
                                Text(t(lang, "त्यजतु", "Skip"), color = onSurfaceVariantColor)
                            }

                            Row(
                                horizontalArrangement = Arrangement.spacedBy(8.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                if (safeIndex > 0) {
                                    Button(
                                        onClick = { stepIndex = safeIndex - 1 },
                                        shape = RoundedCornerShape(10.dp),
                                        contentPadding = PaddingValues(horizontal = 12.dp, vertical = 8.dp)
                                    ) {
                                        Text(t(lang, "← पूर्वम्", "← Back"), fontWeight = FontWeight.Bold)
                                    }
                                }

                                Button(
                                    onClick = { advanceOrFinish() },
                                    shape = RoundedCornerShape(10.dp),
                                    contentPadding = PaddingValues(horizontal = 14.dp, vertical = 8.dp)
                                ) {
                                    Text(
                                        text = if (safeIndex == activeSteps.lastIndex) t(lang, "समाप्तम् ✓", "Done ✓") else t(lang, "अग्रिमम् →", "Next →"),
                                        fontWeight = FontWeight.Bold
                                    )
                                }
                            }
                        }
                    }
                }

                if (!placeBelow) {
                    Canvas(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(9.dp)
                    ) {
                        val triangle = Path().apply {
                            moveTo(localArrowCenterX - arrowHalfWidthPx, 0f)
                            lineTo(localArrowCenterX + arrowHalfWidthPx, 0f)
                            lineTo(localArrowCenterX, size.height)
                            close()
                        }
                        drawPath(triangle, color = surfaceColor)
                        drawLine(
                            color = primaryColor,
                            start = Offset(localArrowCenterX - arrowHalfWidthPx, 0f),
                            end = Offset(localArrowCenterX, size.height),
                            strokeWidth = 1.5.dp.toPx()
                        )
                        drawLine(
                            color = primaryColor,
                            start = Offset(localArrowCenterX, size.height),
                            end = Offset(localArrowCenterX + arrowHalfWidthPx, 0f),
                            strokeWidth = 1.5.dp.toPx()
                        )
                    }
                }
            }
        }
    }
}
