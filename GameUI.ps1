$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -Path @("$PSScriptRoot\GameEngine.cs", "$PSScriptRoot\ThemeHelper.cs", "$PSScriptRoot\SnakeEntity.cs", "$PSScriptRoot\BotAI.cs") -ReferencedAssemblies System.Drawing

$scoreFile = Join-Path -Path $PSScriptRoot -ChildPath "highscore"
$cellSize = 20
$engine = New-Object SnakeCore.GameEngine(25,20, $scoreFile)
$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 16

$form = New-Object System.Windows.Forms.Form
$form.ClientSize = New-Object System.Drawing.Size((25*$cellSize), (20*$cellSize))
$form.FormBorderStyle = "FixedSingle"
$form.MaximizeBox = $false
$form.Text = $engine.GetStatusTitle()
$form.BackColor = [System.Drawing.Color]::FromArgb(30,30,30)

$engine.add_OnGameOver({
    $form.Text = $engine.GetStatusTitle()
})

$engine.add_OnScoreChanged({
    $form.Text = $engine.GetStatusTitle()
})

$engine.add_OnGameModeChanged({
    $form.Text = $engine.GetStatusTitle()
})

$prop = $form.GetType().GetProperty("DoubleBuffered", [System.Reflection.BindingFlags]"Instance,NonPublic")
$prop.SetValue($form, $true, $null)

$foodBrush = [SnakeCore.ThemeHelper]::GetBrush("Red")
$foodPen = [SnakeCore.ThemeHelper]::GetDarkerPen("Red")

$snakeBrush = [SnakeCore.ThemeHelper]::GetBrush($engine.Player.BodyColor.ToString())
$snakePenBrush = [SnakeCore.ThemeHelper]::GetDarkerBrush($engine.Player.BodyColor.ToString())

$bonusBrush = [SnakeCore.ThemeHelper]::GetBrush("Gold")
$bonusPen = [SnakeCore.ThemeHelper]::GetDarkerPen("Gold")

$obstaclesBrush = [SnakeCore.ThemeHelper]::GetBrush("Gray")
$obstaclesPen = [SnakeCore.ThemeHelper]::GetDarkerPen("Gray")

$botBrushes = @{}
$botPenBrushes = @{}
foreach ($colorName in @("Purple", "Pink", "Yellow", "Red", "Black", "Cyan"))
{
    $botBrushes[$colorName] = [SnakeCore.ThemeHelper]::GetBrush($colorName)
    $botPenBrushes[$colorName] = [SnakeCore.ThemeHelper]::GetDarkerBrush($colorName)
}

$gameOverFont = New-Object System.Drawing.Font("Consolas", 40, [System.Drawing.FontStyle]::Bold)
$cellPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(45,45,45), 1)

$form.Add_Paint({
    param($sender, $e)
    
    for ($i = 0; $i -le $engine.GridWidth; $i++)
    {
        $x = $i * $cellSize
        $e.Graphics.DrawLine($cellPen, $x, 0, $x, ($engine.GridHeight*$cellSize))
    }

    for ($i = 0; $i -le $engine.GridHeight; $i++)
    {
        $y = $i * $cellSize
        $e.Graphics.DrawLine($cellPen, 0, $y, ($engine.GridWidth*$cellSize), $y)
    }

    
    for ($i = 0; $i -lt $engine.Foods.Count; $i++)
    {
        [SnakeCore.Food] $food = $engine.Foods[$i]
        $currentFoodBrush = if($food.IsBonus) {$bonusBrush} else {$foodBrush}
        $currenFoodPen = if ($food.IsBonus) {$bonusPen} else {$foodPen}
        
        if ($food.IsBonus)
        {
            $interpY = $food.PreviousY + ($food.Y - $food.PreviousY) * $food.MoveProgress
        }
        else {$interpY = $food.Y}

        $e.Graphics.FillPolygon($currentFoodBrush, [SnakeCore.ThemeHelper]::GetDiamondPoints($engine.Foods[$i].X, $interpY, $cellSize))
        $e.Graphics.DrawPolygon($currenFoodPen, [SnakeCore.ThemeHelper]::GetDiamondPoints($engine.Foods[$i].X, $interpY, $cellSize))
    }

    
    $outerRects = [SnakeCore.ThemeHelper]::GetSnakeRibbonRects($engine.Player, $cellSize, 0)
    $innerRects = [SnakeCore.ThemeHelper]::GetSnakeRibbonRects($engine.Player, $cellSize, 2)

    if ($outerRects.Count -gt 0 -and $innerRects.Count -gt 0)
    {
        $e.Graphics.FillRectangles($snakePenBrush, $outerRects)
        $e.Graphics.FillRectangles($snakeBrush, $innerRects)
    }

    for ($i = 0; $i -lt $engine.Enemies.Count; $i++)
    {
        $outerEnemyRects = [SnakeCore.ThemeHelper]::GetSnakeRibbonRects($engine.Enemies[$i], $cellSize, 0)
        $innerEnemyRects = [SnakeCore.ThemeHelper]::GetSnakeRibbonRects($engine.Enemies[$i], $cellSize, 2)
        
        $cName = $engine.Enemies[$i].BodyColor.ToString()

        if ($outerEnemyRects.Count -gt 0 -and $innerEnemyRects.Count -gt 0)
        {
            $e.Graphics.FillRectangles($botPenBrushes[$cName], $outerEnemyRects)
            $e.Graphics.FillRectangles($botBrushes[$cName], $innerEnemyRects)
        }
    }

    for ($i = 0; $i -lt $engine.Obstacles.Count; $i++)
    {
        $rect = [SnakeCore.ThemeHelper]::GetCellRect($engine.Obstacles[$i].X, $engine.Obstacles[$i].Y, $cellSize)
        $e.Graphics.FillRectangle($obstaclesBrush, $rect)
        $e.Graphics.DrawRectangle($obstaclesPen, $rect)
    }

    if ($engine.IsGameOver)
    {
        $e.Graphics.DrawString("Игра окончена", $gameOverFont, $foodBrush, 40, 150)
    }
})

$form.Add_KeyDown({
    param($sender, $e)

    switch ($e.KeyCode)
    {
        {$_ -in "Up", "W"} {$engine.Player.ChangeDirection([SnakeCore.Direction]::Up)}
        {$_ -in "Down", "S"} {$engine.Player.ChangeDirection([SnakeCore.Direction]::Down)}
        {$_ -in "Left", "A"} {$engine.Player.ChangeDirection([SnakeCore.Direction]::Left)}
        {$_ -in "Right", "D"} {$engine.Player.ChangeDirection([SnakeCore.Direction]::Right)}
        "R" {
            if ($engine.IsGameOver)
            {
                $engine.Reset()
                $form.Invalidate()
            }
        }
        "M"
        {
            $engine.ChangeGameMode()
        }
        "Space" { $timer.Enabled = -not $timer.Enabled }
        "ShiftKey" { $engine.Player.IsBoosting = $true }
    }
})
$form.Add_KeyUp({
    param($sender, $e)

    switch ($e.KeyCode) {
        "ShiftKey" { $engine.Player.IsBoosting = $false }
    }
})

$timer.Add_Tick({
    if (-not $engine.IsGameOver)
    {
        $engine.Update(16)
        $form.Invalidate()
    }
})

$form.Add_FormClosed({
    $timer.Stop()
    $foodBrush.Dispose()
    $snakeBrush.Dispose()
    $bonusBrush.Dispose()
    $obstaclesBrush.Dispose()
    $snakePenBrush.Dispose();
    
    $gameOverFont.Dispose()
    
    $cellPen.Dispose()
    $foodPen.Dispose()
    $bonusPen.Dispose()
    $obstaclesPen.Dispose()

    foreach ($b in $botBrushes.Values)
    {
        $b.Dispose()
    }
    foreach ($bp in $botPenBrushes.Values)
    {
        $bp.Dispose()
    }
})



$timer.Start()
[void]$form.ShowDialog()