using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameController : MonoBehaviour
{
    #region Enums and Public Variables

    // --- 游戏模式与难度定义 ---
    public enum GameMode { PvP, PvE }
    public enum Difficulty { Easy, Medium, Hard }

    // --- UI元素引用 (需要在Unity Inspector中拖拽关联) ---
    [Header("UI Panels")]
    public GameObject menuPanel;
    public GameObject difficultyPanel;
    public GameObject gamePanel;

    [Header("Game UI Elements")]
    public Button[] cellButtons;
    public TextMeshProUGUI statusText;
    public Button resetButton;

    // 在这里添加新的变量来存放你的图片
    [Header("Player Sprites")]
    public Sprite xSprite;
    public Sprite oSprite;

    #endregion

    #region Private Game State Variables

    private GameMode currentMode;
    private Difficulty currentDifficulty;

    private string currentPlayer;    // "X" 或者 "O"
    private int[] boardState;      // 0: 空, 1: X, 2: O
    private bool isGameActive;

    #endregion

    #region Unity Lifecycle Methods

    void Start()
    {
        // 游戏启动时，只显示主菜单
        ShowMenu();
        resetButton.onClick.AddListener(ShowMenu); // 重置按钮改为返回主菜单
    }

    #endregion

    #region UI Control Methods (由按钮调用)

    public void ShowMenu()
    {
        menuPanel.SetActive(true);
        difficultyPanel.SetActive(false);
        gamePanel.SetActive(false);
    }

    public void StartPvPGame()
    {
        currentMode = GameMode.PvP;
        menuPanel.SetActive(false);
        StartGame();
    }

    public void OnPvEButtonClicked()
    {
        menuPanel.SetActive(false);
        difficultyPanel.SetActive(true);
    }

    public void SetDifficultyAndStart(int difficulty)
    {
        currentMode = GameMode.PvE;
        currentDifficulty = (Difficulty)difficulty;
        difficultyPanel.SetActive(false);
        StartGame();
    }

    #endregion

    #region Core Game Logic

    void StartGame()
    {
        gamePanel.SetActive(true);
        isGameActive = true;
        currentPlayer = "X";
        boardState = new int[9];

        statusText.text = "轮到 " + currentPlayer;

        for (int i = 0; i < cellButtons.Length; i++)
        {
            // 获取按钮下的Image组件
            Image markImage = cellButtons[i].transform.Find("MarkImage").GetComponent<Image>();

            // 禁用Image组件让它不显示
            markImage.gameObject.SetActive(false);
            cellButtons[i].interactable = true;

            int index = i;
            cellButtons[i].onClick.RemoveAllListeners();
            cellButtons[i].onClick.AddListener(() => OnCellClicked(index));
        }
    }

    void OnCellClicked(int index)
    {
        if (boardState[index] != 0 || !isGameActive)
        {
            return;
        }

        boardState[index] = (currentPlayer == "X") ? 1 : 2;

        // 1. 获取到我们创建的 MarkImage 上的 Image 组件
        Image markImage = cellButtons[index].transform.Find("MarkImage").GetComponent<Image>();

        // 2. 根据当前玩家，设置对应的Sprite
        markImage.sprite = (currentPlayer == "X") ? xSprite : oSprite;

        // 3. 激活Image组件，让它显示出来
        markImage.gameObject.SetActive(true);

        cellButtons[index].interactable = false;

        if (EvaluateBoard() == -10) // 玩家X获胜
        {
            EndGame("X 获胜!");
        }
        else if (EvaluateBoard() == 10) // AI O获胜
        {
            EndGame("O 获胜!");
        }
        else if (!IsMovesLeft())
        {
            EndGame("平局!");
        }
        else
        {
            SwitchPlayer();
        }
    }

    void SwitchPlayer()
    {
        currentPlayer = (currentPlayer == "X") ? "O" : "X";
        statusText.text = "轮到 " + currentPlayer;

        if (currentMode == GameMode.PvE && currentPlayer == "O" && isGameActive)
        {
            // 禁用所有按钮，防止玩家在AI思考时点击
            SetAllButtonsInteractable(false);
            Invoke("AIMove", 0.5f);
        }
    }

    void EndGame(string message)
    {
        isGameActive = false;
        statusText.text = message;
        SetAllButtonsInteractable(false);
    }

    #endregion

    #region AI Logic Dispatcher and Implementations

    // AI行动的统一入口
    void AIMove()
    {
        switch (currentDifficulty)
        {
            case Difficulty.Easy:
                EasyAIMove();
                break;
            case Difficulty.Medium:
                MediumAIMove();
                break;
            case Difficulty.Hard:
                HardAIMove();
                break;
        }
        // AI行动后，重新启用按钮
        if (isGameActive) SetAllButtonsInteractable(true);
    }

    // --- 简单AI: 只会赢，不会防守 ---
    void EasyAIMove()
    {
        for (int i = 0; i < 9; i++)
        {
            if (boardState[i] == 0)
            {
                boardState[i] = 2;
                if (EvaluateBoard() == 10)
                {
                    boardState[i] = 0;
                    OnCellClicked(i);
                    return;
                }
                boardState[i] = 0;
            }
        }
        int randomIndex;
        do
        {
            randomIndex = Random.Range(0, 9);
        } while (boardState[randomIndex] != 0);
        OnCellClicked(randomIndex);
    }

    // --- 中等AI: 概率犯错 ---
    void MediumAIMove()
    {
        if (Random.value > 0.75f)
        { // 25%概率犯错
            SimpleReactiveAIMove();
        }
        else
        {
            HardAIMove();
        }
    }

    void SimpleReactiveAIMove()
    {
        // 1. 检查能否赢
        for (int i = 0; i < 9; i++)
        {
            if (boardState[i] == 0)
            {
                boardState[i] = 2;
                if (EvaluateBoard() == 10) { boardState[i] = 0; OnCellClicked(i); return; }
                boardState[i] = 0;
            }
        }
        // 2. 检查能否防守
        for (int i = 0; i < 9; i++)
        {
            if (boardState[i] == 0)
            {
                boardState[i] = 1;
                if (EvaluateBoard() == -10) { boardState[i] = 0; OnCellClicked(i); return; }
                boardState[i] = 0;
            }
        }
        // 3. 随机
        int randomIndex;
        do { randomIndex = Random.Range(0, 9); }
        while (boardState[randomIndex] != 0);
        OnCellClicked(randomIndex);
    }

    // --- 困难AI: Minimax完美逻辑 ---
    void HardAIMove()
    {
        int bestVal = -1000;
        int bestMove = -1;
        for (int i = 0; i < 9; i++)
        {
            if (boardState[i] == 0)
            {
                boardState[i] = 2;
                int moveVal = Minimax(false);
                boardState[i] = 0;
                if (moveVal > bestVal)
                {
                    bestMove = i;
                    bestVal = moveVal;
                }
            }
        }
        if (bestMove != -1) OnCellClicked(bestMove);
    }

    int Minimax(bool isMax)
    {
        int score = EvaluateBoard();
        if (score == 10 || score == -10) return score;
        if (!IsMovesLeft()) return 0;

        if (isMax)
        {
            int best = -1000;
            for (int i = 0; i < 9; i++)
            {
                if (boardState[i] == 0)
                {
                    boardState[i] = 2;
                    best = Mathf.Max(best, Minimax(false));
                    boardState[i] = 0;
                }
            }
            return best;
        }
        else
        {
            int best = 1000;
            for (int i = 0; i < 9; i++)
            {
                if (boardState[i] == 0)
                {
                    boardState[i] = 1;
                    best = Mathf.Min(best, Minimax(true));
                    boardState[i] = 0;
                }
            }
            return best;
        }
    }

    #endregion

    #region Helper Methods

    // 评估棋盘状态
    int EvaluateBoard()
    {
        // 检查行
        for (int row = 0; row < 3; row++)
        {
            if (boardState[row * 3] != 0 && boardState[row * 3] == boardState[row * 3 + 1] && boardState[row * 3 + 1] == boardState[row * 3 + 2])
            {
                return boardState[row * 3] == 2 ? 10 : -10;
            }
        }
        // 检查列
        for (int col = 0; col < 3; col++)
        {
            if (boardState[col] != 0 && boardState[col] == boardState[col + 3] && boardState[col + 3] == boardState[col + 6])
            {
                return boardState[col] == 2 ? 10 : -10;
            }
        }
        // 检查对角线
        if (boardState[0] != 0 && boardState[0] == boardState[4] && boardState[4] == boardState[8])
        {
            return boardState[0] == 2 ? 10 : -10;
        }
        if (boardState[2] != 0 && boardState[2] == boardState[4] && boardState[4] == boardState[6])
        {
            return boardState[2] == 2 ? 10 : -10;
        }
        return 0; // 没有赢家
    }

    // 是否还有空位
    bool IsMovesLeft()
    {
        for (int i = 0; i < boardState.Length; i++)
        {
            if (boardState[i] == 0) return true;
        }
        return false;
    }

    // 设置所有棋盘按钮的可交互状态
    void SetAllButtonsInteractable(bool interactable)
    {
        foreach (var button in cellButtons)
        {
            if (boardState[System.Array.IndexOf(cellButtons, button)] == 0) // 只影响空格子
            {
                button.interactable = interactable;
            }
        }
    }

    #endregion
}