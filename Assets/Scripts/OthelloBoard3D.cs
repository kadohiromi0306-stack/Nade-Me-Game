
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class OthelloBoard3D : MonoBehaviour
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    [Header("3D盤面")]
    [SerializeField] private Othello3DBoard board3D;

    [Header("盤面")]
    [SerializeField] private Transform board;
    [SerializeField] private GameObject cellPrefab;

    [Header("置ける場所の表示")]
    [SerializeField]
    private Color normalCellColor =
    new Color(54f / 255f, 158f / 255f, 11f / 255f);

    [SerializeField]
    private Color legalMoveColor =
        new Color(120f / 255f, 220f / 255f, 80f / 255f);

    [Header("置ける場所の壁エフェクト")]
    [SerializeField] private GameObject moveCellEffectPrefab;

    private GameObject[,] moveCellEffects = new GameObject[8, 8];

    [Header("石")]
    [SerializeField] private GameObject stonePrefab;

    [Header("CPU設定")]
    [SerializeField] private float cpuThinkTime = 0.8f;

    [Header("難易度ボタン")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button normalButton;
    [SerializeField] private Button hardButton;

    [Header("先攻・後攻")]
    [SerializeField] private Button firstButton;
    [SerializeField] private Button secondButton;

    private int playerStone = 1;
    private int cpuStone = 2;

    [Header("ボタンカラー")]
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color normalColor = Color.white;

    [Header("ゲーム情報")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text blackCountText;
    [SerializeField] private TMP_Text whiteCountText;

    [Header("結果画面")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text finalScoreText;

    [Header("画面切り替え")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject gamePanel;

    private Button[] cells = new Button[64];

    // 0 = 空き、1 = 黒、2 = 白
    private int[,] boardData = new int[8, 8];

    private int currentPlayer = 1;
    private bool cpuThinking = false;
    private bool gameEnded = false;

    // オートモード
    private bool autoMode = false;
    private bool autoCoroutineRunning = false;

    private Difficulty difficulty = Difficulty.Normal;

    private static readonly int[,] weights =
    {
        { 120, -25,  20,   5,   5,  20, -25, 120 },
        { -25, -45,  -5,  -5,  -5,  -5, -45, -25 },
        {  20,  -5,  15,   3,   3,  15,  -5,  20 },
        {   5,  -5,   3,   3,   3,   3,  -5,   5 },
        {   5,  -5,   3,   3,   3,   3,  -5,   5 },
        {  20,  -5,  15,   3,   3,  15,  -5,  20 },
        { -25, -45,  -5,  -5,  -5,  -5, -45, -25 },
        { 120, -25,  20,   5,   5,  20, -25, 120 }
    };

    private void Start()
    {
        if (board3D == null)
        {
            Debug.LogError("Othello3DBoardが設定されていません！");
            return;
        }

        // 3D盤面の準備を先に完了させる
        board3D.InitializeBoardView();

        if (easyButton != null)
            easyButton.onClick.AddListener(() => SetDifficulty(Difficulty.Easy));

        if (normalButton != null)
            normalButton.onClick.AddListener(() => SetDifficulty(Difficulty.Normal));

        if (hardButton != null)
            hardButton.onClick.AddListener(() => SetDifficulty(Difficulty.Hard));

        if (firstButton != null)
            firstButton.onClick.AddListener(SelectFirst);

        if (secondButton != null)
            secondButton.onClick.AddListener(SelectSecond);

        SetDifficulty(Difficulty.Normal);

        InitializeBoard();
    }

    // 先攻を選択
    private void SelectFirst()
    {
        playerStone = 1;
        cpuStone = 2;

        autoMode = false;
        InitializeBoard();

        Debug.Log("先攻：あなたは黒");
    }

    // 後攻を選択
    private void SelectSecond()
    {
        playerStone = 2;
        cpuStone = 1;

        autoMode = false;
        InitializeBoard();

        Debug.Log("後攻：あなたは白");
    }

    // 難易度変更
    public void SetDifficulty(Difficulty newDifficulty)
    {
        difficulty = newDifficulty;

        UpdateDifficultyButtons();

        Debug.Log("難易度：" + difficulty);
    }

    private void UpdateDifficultyButtons()
    {
        SetButtonColor(easyButton, difficulty == Difficulty.Easy);
        SetButtonColor(normalButton, difficulty == Difficulty.Normal);
        SetButtonColor(hardButton, difficulty == Difficulty.Hard);
    }

    private void SetButtonColor(Button button, bool selected)
    {
        if (button == null)
            return;

        Image image = button.GetComponent<Image>();

        if (image != null)
            image.color = selected ? selectedColor : normalColor;
    }

    private void InitializeBoard()
    {
        boardData = new int[8, 8];

        boardData[3, 3] = 2;
        boardData[3, 4] = 1;
        boardData[4, 3] = 1;
        boardData[4, 4] = 2;

        currentPlayer = 1;
        gameEnded = false;
        cpuThinking = false;

        if (resultPanel != null)
            resultPanel.SetActive(false);

        UpdateBoard();
        UpdateGameUI();

        StartTurn();
    }


    private void Update()
    {
        // キーボードが接続されているか確認
        if (Keyboard.current != null)
        {
            // Aキーでオートモード切り替え
            if (Keyboard.current.aKey.wasPressedThisFrame)
            {
                if (gameEnded)
                    return;

                autoMode = !autoMode;

                Debug.Log(autoMode
                    ? "オートモード ON"
                    : "オートモード OFF");

                if (autoMode)
                {
                    StartAutoMode();
                }
            }
        }

        // マウスが接続されているか確認
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (gameEnded || cpuThinking || autoMode)
                return;

            if (currentPlayer != playerStone)
                return;

            // UIの上をクリックした場合は無視
            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
                return;

            // クリック位置からマス目を取得
            Vector2 mousePosition = Mouse.current.position.ReadValue();

            if (board3D.TryGetCellFromScreenPoint(
                mousePosition,
                out int row,
                out int col))
            {
                PlaceStone(row, col);
            }
        }
    }


    // プレイヤーの操作
    private void PlaceStone(int row, int col)
    {
        if (gameEnded || cpuThinking || currentPlayer != playerStone)
            return;

        if (!CanPlaceStone(boardData, col, row, playerStone))
            return;

        // 石を置く
        boardData[row, col] = playerStone;

        // ひっくり返す石を取得
        List<Vector2Int> flippedStones =
            FlipStones(boardData, col, row, playerStone);

        // アニメーション中は操作できないようにする
        cpuThinking = true;

        UpdateGameUI();

        StartCoroutine(PlayerMoveAnimation(
            row, col, playerStone, flippedStones
        ));
    }

    private IEnumerator PlayerMoveAnimation(
    int row,
    int col,
    int player,
    List<Vector2Int> flippedStones)
    {
        yield return StartCoroutine(
            AnimateMove(row, col, player, flippedStones)
        );

        currentPlayer = cpuStone;
        cpuThinking = false;

        UpdateGameUI();

        StartTurn();
    }

    // ターン開始
    private void StartTurn()
    {
        UpdateMoveCellEffects();

        if (gameEnded)
            return;

        // オートモード中は専用処理に任せる
        if (autoMode)
        {
            if (!autoCoroutineRunning && !cpuThinking)
                StartAutoMode();

            return;
        }

        if (!HasValidMove(boardData, currentPlayer))
        {
            Debug.Log(
                (currentPlayer == playerStone ? "プレイヤー" : "CPU")
                + "はパスします。"
            );

            currentPlayer = currentPlayer == 1 ? 2 : 1;

            // パス後の置ける場所を更新
            UpdateBoard();
            UpdateMoveCellEffects();

            UpdateGameUI();

            if (!HasValidMove(boardData, currentPlayer))
            {
                EndGame();
                return;
            }
        }

        if (currentPlayer == cpuStone)
            StartCoroutine(CPUTurn());
    }

    // CPUのターン
    private IEnumerator CPUTurn()
    {
        cpuThinking = true;
        UpdateGameUI();

        yield return new WaitForSeconds(cpuThinkTime);

        Vector2Int move = ChooseCPUMove();

        if (move.x >= 0)
        {
            boardData[move.y, move.x] = cpuStone;

            List<Vector2Int> flippedStones =
                FlipStones(boardData, move.x, move.y, cpuStone);

            yield return StartCoroutine(
                AnimateMove(move.y, move.x, cpuStone, flippedStones)
            );
        }

        cpuThinking = false;
        currentPlayer = playerStone;

        UpdateBoard();
        UpdateGameUI();

        StartTurn();
    }

    // CPUの手を選択
    private Vector2Int ChooseCPUMove()
    {
        List<Vector2Int> moves = GetLegalMoves(boardData, cpuStone);

        if (moves.Count == 0)
            return new Vector2Int(-1, -1);

        // かんたん：ランダム
        if (difficulty == Difficulty.Easy)
        {
            return moves[Random.Range(0, moves.Count)];
        }

        // ふつう：ひっくり返せる石が最も多い場所
        if (difficulty == Difficulty.Normal)
        {
            Vector2Int bestMove = moves[0];
            int bestCount = -1;

            foreach (Vector2Int move in moves)
            {
                int count = CountFlips(
                    boardData,
                    move.x,
                    move.y,
                    cpuStone
                );

                if (count > bestCount)
                {
                    bestCount = count;
                    bestMove = move;
                }
            }

            return bestMove;
        }

        // 最強：先読みAI
        int emptyCount = CountEmpty(boardData);

        // 通常は6手先まで読む
        // 終盤は残り10マス以下なら最後まで読む
        int depth = emptyCount <= 10 ? emptyCount + 2 : 6;

        int bestValue = int.MinValue;
        Vector2Int bestHardMove = moves[0];

        foreach (Vector2Int move in OrderMoves(boardData, moves, cpuStone))
        {
            int[,] nextBoard = (int[,])boardData.Clone();

            nextBoard[move.y, move.x] = cpuStone;
            FlipStones(nextBoard, move.x, move.y, cpuStone);

            int opponent = cpuStone == 1 ? 2 : 1;

            int value = Search(
                nextBoard,
                opponent,
                depth - 1,
                int.MinValue,
                int.MaxValue
            );

            if (value > bestValue)
            {
                bestValue = value;
                bestHardMove = move;
            }
        }

        return bestHardMove;
    }

    // ミニマックス探索＋αβ枝刈り
    private int Search(
        int[,] data,
        int player,
        int depth,
        int alpha,
        int beta)
    {
        List<Vector2Int> moves = GetLegalMoves(data, player);

        if (moves.Count == 0)
        {
            int opponent = player == 1 ? 2 : 1;

            if (!HasValidMove(data, opponent))
                return EvaluateTerminal(data);

            if (depth <= 0)
                return EvaluateBoard(data);

            return Search(data, opponent, depth - 1, alpha, beta);
        }

        if (depth <= 0)
            return EvaluateBoard(data);

        bool maximizing = player == cpuStone;

        int bestValue = maximizing ? int.MinValue : int.MaxValue;

        foreach (Vector2Int move in OrderMoves(data, moves, player))
        {
            int[,] nextBoard = CopyBoard(data);

            nextBoard[move.y, move.x] = player;
            FlipStones(nextBoard, move.x, move.y, player);

            int value = Search(
                nextBoard,
                player == 1 ? 2 : 1,
                depth - 1,
                alpha,
                beta
            );

            if (maximizing)
            {
                bestValue = Mathf.Max(bestValue, value);
                alpha = Mathf.Max(alpha, bestValue);
            }
            else
            {
                bestValue = Mathf.Min(bestValue, value);
                beta = Mathf.Min(beta, bestValue);
            }

            if (beta <= alpha)
                break;
        }

        return bestValue;
    }

    // 盤面評価：CPUから見た有利さ
    // 盤面評価：CPUから見た有利さ
    private int EvaluateBoard(int[,] data)
    {
        int score = 0;
        int cpuCount = 0;
        int playerCount = 0;

        int emptyCount = CountEmpty(data);

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                int value = data[y, x];

                if (value == 0)
                    continue;

                if (value == cpuStone)
                    cpuCount++;
                else
                    playerCount++;

                score += value == cpuStone
                    ? weights[y, x]
                    : -weights[y, x];
            }
        }

        // 石の数は終盤ほど重要
        int discDifference = cpuCount - playerCount;

        score += discDifference * (emptyCount <= 12 ? 8 : 2);

        // 置ける場所の多さを評価
        int cpuMoves = GetLegalMoves(data, cpuStone).Count;
        int playerMoves = GetLegalMoves(data, playerStone).Count;

        score += (cpuMoves - playerMoves) * 8;

        return score;
    }

    private void StartAutoMode()
    {
        if (!autoMode || gameEnded || cpuThinking || autoCoroutineRunning)
            return;

        StartCoroutine(AutoTurn());
    }

    private IEnumerator AutoTurn()
    {
        autoCoroutineRunning = true;

        while (autoMode && !gameEnded)
        {
            yield return new WaitForSeconds(0.3f);

            if (!autoMode || gameEnded)
                break;

            // 現在のプレイヤーが置けない場合はパス
            if (!HasValidMove(boardData, currentPlayer))
            {
                currentPlayer = currentPlayer == 1 ? 2 : 1;

                UpdateBoard();
                UpdateMoveCellEffects();
                UpdateGameUI();

                // 相手も置けなければ終了
                if (!HasValidMove(boardData, currentPlayer))
                {
                    EndGame();
                    break;
                }

                continue;
            }

            List<Vector2Int> moves =
                GetLegalMoves(boardData, currentPlayer);

            Vector2Int move;

            // 黒と白の両方を自動操作
            if (currentPlayer == playerStone)
                move = ChooseAutoPlayerMove(moves);
            else
                move = ChooseCPUMove();

            if (move.x >= 0)
            {
                boardData[move.y, move.x] = currentPlayer;

                List<Vector2Int> flippedStones =
                    FlipStones(
                        boardData,
                        move.x,
                        move.y,
                        currentPlayer
                    );

                yield return StartCoroutine(
                    AnimateMove(
                        move.y,
                        move.x,
                        currentPlayer,
                        flippedStones
                    )
                );
            }

            // 次のプレイヤーへ
            currentPlayer = currentPlayer == 1 ? 2 : 1;

            UpdateBoard();
            UpdateMoveCellEffects();
            UpdateGameUI();
        }

        autoCoroutineRunning = false;
    }

    private Vector2Int ChooseAutoPlayerMove(List<Vector2Int> moves)
    {
        if (moves.Count == 0)
            return new Vector2Int(-1, -1);

        int stone = playerStone;
        int opponent = cpuStone;

        // かんたん：ランダム
        if (difficulty == Difficulty.Easy)
            return moves[Random.Range(0, moves.Count)];

        // ふつう：ひっくり返す数が最大の場所
        if (difficulty == Difficulty.Normal)
        {
            int bestScore = -1;
            List<Vector2Int> bestMoves = new List<Vector2Int>();

            foreach (Vector2Int move in moves)
            {
                int score = CountFlips(
                    boardData, move.x, move.y, stone
                );

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                    bestMoves.Add(move);
                }
                else if (score == bestScore)
                {
                    bestMoves.Add(move);
                }
            }

            return bestMoves[Random.Range(0, bestMoves.Count)];
        }

        // 最強：先読みAI
        int emptyCount = CountEmpty(boardData);
        int depth = emptyCount <= 10 ? emptyCount + 2 : 6;

        int bestValue = int.MaxValue;
        List<Vector2Int> bestHardMoves = new List<Vector2Int>();

        foreach (Vector2Int move in OrderMoves(boardData, moves, stone))
        {
            int[,] nextBoard = CopyBoard(boardData);

            nextBoard[move.y, move.x] = stone;
            FlipStones(nextBoard, move.x, move.y, stone);

            int value = Search(
                nextBoard,
                opponent,
                depth - 1,
                int.MinValue,
                int.MaxValue
            );

            if (value < bestValue)
            {
                bestValue = value;
                bestHardMoves.Clear();
                bestHardMoves.Add(move);
            }
            else if (value == bestValue)
            {
                bestHardMoves.Add(move);
            }
        }

        return bestHardMoves[Random.Range(0, bestHardMoves.Count)];
    }

    private int EvaluateTerminal(int[,] data)
    {
        int cpuCount = 0;
        int playerCount = 0;

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (data[y, x] == cpuStone)
                    cpuCount++;

                if (data[y, x] == playerStone)
                    playerCount++;
            }
        }

        int difference = cpuCount - playerCount;

        if (difference > 0)
            return 100000 + difference;

        if (difference < 0)
            return -100000 + difference;

        return 0;
    }

    // 探索順序：有利な場所を先に調べる
    private List<Vector2Int> OrderMoves(
        int[,] data,
        List<Vector2Int> moves,
        int player)
    {
        List<Vector2Int> ordered = new List<Vector2Int>(moves);

        ordered.Sort((a, b) =>
        {
            int scoreA = weights[a.y, a.x] * 10
                + CountFlips(data, a.x, a.y, player);

            int scoreB = weights[b.y, b.x] * 10
                + CountFlips(data, b.x, b.y, player);

            return scoreB.CompareTo(scoreA);
        });

        return ordered;
    }

    private List<Vector2Int> GetLegalMoves(int[,] data, int player)
    {
        List<Vector2Int> moves = new List<Vector2Int>();

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (CanPlaceStone(data, x, y, player))
                    moves.Add(new Vector2Int(x, y));
            }
        }

        return moves;
    }

    private bool CanPlaceStone(int[,] data, int x, int y, int player)
    {
        if (!IsInside(x, y) || data[y, x] != 0)
            return false;

        int opponent = player == 1 ? 2 : 1;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                int nx = x + dx;
                int ny = y + dy;

                if (!IsInside(nx, ny) || data[ny, nx] != opponent)
                    continue;

                while (IsInside(nx, ny))
                {
                    if (data[ny, nx] == 0)
                        break;

                    if (data[ny, nx] == player)
                        return true;

                    nx += dx;
                    ny += dy;
                }
            }
        }

        return false;
    }

    private int CountFlips(int[,] data, int x, int y, int player)
    {
        if (!CanPlaceStone(data, x, y, player))
            return 0;

        int opponent = player == 1 ? 2 : 1;
        int total = 0;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                int nx = x + dx;
                int ny = y + dy;
                int count = 0;

                while (IsInside(nx, ny) && data[ny, nx] == opponent)
                {
                    count++;
                    nx += dx;
                    ny += dy;
                }

                if (count > 0 &&
                    IsInside(nx, ny) &&
                    data[ny, nx] == player)
                {
                    total += count;
                }
            }
        }

        return total;
    }

    private List<Vector2Int> FlipStones(
    int[,] data, int x, int y, int player)
    {
        int opponent = player == 1 ? 2 : 1;

        List<Vector2Int> flipped = new List<Vector2Int>();

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                int nx = x + dx;
                int ny = y + dy;

                if (!IsInside(nx, ny) || data[ny, nx] != opponent)
                    continue;

                int checkX = nx;
                int checkY = ny;

                while (IsInside(checkX, checkY) &&
                       data[checkY, checkX] == opponent)
                {
                    checkX += dx;
                    checkY += dy;
                }

                if (!IsInside(checkX, checkY) ||
                    data[checkY, checkX] != player)
                    continue;

                while (nx != checkX || ny != checkY)
                {
                    data[ny, nx] = player;

                    flipped.Add(new Vector2Int(nx, ny));

                    nx += dx;
                    ny += dy;
                }
            }
        }

        // 置いた石から近い順に並べる
        flipped.Sort((a, b) =>
        {
            int distanceA = Mathf.Max(
                Mathf.Abs(a.x - x),
                Mathf.Abs(a.y - y)
            );

            int distanceB = Mathf.Max(
                Mathf.Abs(b.x - x),
                Mathf.Abs(b.y - y)
            );

            return distanceA.CompareTo(distanceB);
        });

        return flipped;
    }

    private IEnumerator AnimateMove(
    int row,
    int col,
    int player,
    List<Vector2Int> flippedStones)
    {
        // 最初に置いた石を表示
        board3D.SetStone(row, col, player);

        // 置いた石が表示されるまで少し待つ
        yield return new WaitForSeconds(0.1f);

        // 近い石から順番に裏返す
        foreach (Vector2Int stone in flippedStones)
        {
            board3D.SetStone(stone.y, stone.x, player);

            yield return new WaitForSeconds(0.1f);
        }
    }

    private bool HasValidMove(int[,] data, int player)
    {
        return GetLegalMoves(data, player).Count > 0;
    }

    private int[,] CopyBoard(int[,] source)
    {
        int[,] copy = new int[8, 8];

        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                copy[y, x] = source[y, x];

        return copy;
    }

    private int CountEmpty(int[,] data)
    {
        int count = 0;

        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if (data[y, x] == 0)
                    count++;

        return count;
    }

    private bool IsInside(int x, int y)
    {
        return x >= 0 && x < 8 && y >= 0 && y < 8;
    }

    public void CloseResultPanel()
    {
        // リザルト画面を閉じる
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        // 先攻・後攻を初期状態に戻す
        playerStone = 1;
        cpuStone = 2;

        // オートモードを解除
        autoMode = false;

        // ゲームを初期化
        InitializeBoard();

        // 先攻・後攻・難易度ボタンを操作可能にする
        SetSelectionButtonsInteractable(true);

        Debug.Log("ゲームをリセットしました。あなたが先攻です。");
    }

    private void SetSelectionButtonsInteractable(bool value)
    {
        if (easyButton != null)
            easyButton.interactable = value;

        if (normalButton != null)
            normalButton.interactable = value;

        if (hardButton != null)
            hardButton.interactable = value;

        if (firstButton != null)
            firstButton.interactable = value;

        if (secondButton != null)
            secondButton.interactable = value;
    }

    // 3D盤面表示
    private void UpdateBoard()
    {
        if (board3D == null)
        {
            Debug.LogError("Othello3DBoardが設定されていません！");
            return;
        }

        board3D.RefreshBoard(boardData);
    }

    // ゲーム情報表示
    private void UpdateGameUI()
    {
        if (statusText != null)
        {
            if (gameEnded)
                return;

            statusText.text = cpuThinking
                ? "CPU思考中..."
                : currentPlayer == playerStone
                    ? "あなたのターン"
                    : "CPUのターン";
        }

        int black = 0;
        int white = 0;

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (boardData[y, x] == 1) black++;
                if (boardData[y, x] == 2) white++;
            }
        }

        if (blackCountText != null)
            blackCountText.text = "黒：" + black;

        if (whiteCountText != null)
            whiteCountText.text = "白：" + white;
    }

    private void EndGame()
    {
        gameEnded = true;

        int black = 0;
        int white = 0;

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (boardData[y, x] == 1) black++;
                if (boardData[y, x] == 2) white++;
            }
        }

        string result;

        int playerCount = playerStone == 1 ? black : white;
        int cpuCount = cpuStone == 1 ? black : white;

        int winnerStone;
        int loserStone;

        if (playerCount > cpuCount)
        {
            result = "あなたの勝利！";
            winnerStone = playerStone;
            loserStone = cpuStone;
        }
        else if (cpuCount > playerCount)
        {
            result = "CPUの勝利！";
            winnerStone = cpuStone;
            loserStone = playerStone;
        }
        else
        {
            result = "引き分け！";

            // 引き分けの場合はプレイヤーの石から並べる
            winnerStone = playerStone;
            loserStone = cpuStone;
        }

        if (statusText != null)
            statusText.text = result;

        if (resultTitle != null)
            resultTitle.text = result;

        if (finalScoreText != null)
            finalScoreText.text = "黒：" + black + "　白：" + white;

        SetSelectionButtonsInteractable(false);

        StartCoroutine(
            ArrangeStonesAndShowResult(
                winnerStone,
                loserStone,
                playerCount > cpuCount ? playerCount :
                cpuCount > playerCount ? cpuCount :
                playerCount,
                playerCount > cpuCount ? cpuCount :
                cpuCount > playerCount ? playerCount :
                cpuCount
            )
        );

        Debug.Log(result + " 黒：" + black + " 白：" + white);
    }

    private System.Collections.IEnumerator ArrangeStonesAndShowResult(
    int winnerStone,
    int loserStone,
    int winnerCount,
    int loserCount)
    {
        // 試合終了から1秒待つ
        yield return new WaitForSecondsRealtime(1f);

        // 盤面を空にする
        boardData = new int[8, 8];
        UpdateBoard();

        int placedCount = 0;

        // 勝者の石を先に並べる
        for (int y = 7; y >= 0; y--)
        {
            for (int x = 7; x >= 0; x--)
            {
                if (placedCount >= winnerCount)
                    break;

                boardData[y, x] = winnerStone;
                placedCount++;

                UpdateBoard();

                yield return new WaitForSecondsRealtime(0.04f);
            }

            if (placedCount >= winnerCount)
                break;
        }

        // 敗者の石を続けて並べる
        placedCount = 0;

        for (int y = 7; y >= 0; y--)
        {
            for (int x = 7; x >= 0; x--)
            {
                if (boardData[y, x] != 0)
                    continue;

                if (placedCount >= loserCount)
                    break;

                boardData[y, x] = loserStone;
                placedCount++;

                UpdateBoard();

                yield return new WaitForSecondsRealtime(0.04f);
            }

            if (placedCount >= loserCount)
                break;
        }

        // 全て並び終わってから1秒待つ
        yield return new WaitForSecondsRealtime(1f);

        // リザルト画面を表示
        if (resultPanel != null)
            resultPanel.SetActive(true);
    }

    public void BackFromResult()
    {
        StopAllCoroutines();

        gameEnded = false;
        cpuThinking = false;
        autoMode = false;

        SetSelectionButtonsInteractable(true);

        InitializeBoard();
    }

    // 置ける場所の壁エフェクトをすべて更新
    private void UpdateMoveCellEffects()
    {
        // 以前のエフェクトをすべて削除
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (moveCellEffects[y, x] != null)
                {
                    Destroy(moveCellEffects[y, x]);
                    moveCellEffects[y, x] = null;
                }
            }
        }

        if (moveCellEffectPrefab == null)
            return;

        // 現在のプレイヤーが置ける場所を取得
        List<Vector2Int> moves =
            GetLegalMoves(boardData, currentPlayer);

        foreach (Vector2Int move in moves)
        {
            int x = move.x;
            int y = move.y;

            // 3D盤面からマスの中心位置を取得
            Vector3 position = board3D.GetCellEffectPosition(y, x);

            GameObject effect = Instantiate(
                moveCellEffectPrefab,
                position,
                Quaternion.identity
            );

            moveCellEffects[y, x] = effect;
        }
    }
}
