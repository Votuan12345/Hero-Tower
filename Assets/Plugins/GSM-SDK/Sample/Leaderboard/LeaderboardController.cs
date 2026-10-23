using GSM.Core;
using GSM.Events;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardController : MonoBehaviour
{
    // Start is called before the first frame update
    public Text txtLeaderboard;
    public InputField inputScore;
    public Button btnUpdateScore;
    public Button btnReload;
    private void Awake()
    {
        
        btnUpdateScore.onClick.AddListener(UpdateScore);
        btnReload.onClick.AddListener(LoadLeaderBoard);
    }
    IEnumerator Start()
    {
        while (!GSM.Core.GSMCore.Instance.IsLoggedIn)
        {
            yield return null;
        }
        LoadLeaderBoard();
    }
    private void LoadLeaderBoard()
    {
        txtLeaderboard.text=string.Empty; 
        GSMLeaderboard.GetLeaderBoardGlobal(data =>
        {
            for (int i = 0; i < data.leaderboard.Count; i++)
            {
                var item = data.leaderboard[i];
                string text = $"{item.userName} - {item.score}";
                txtLeaderboard.text += text + System.Environment.NewLine;
            }

        }, (statusCode, error) =>
        {

        });
    }
    public void UpdateScore()
    {
        if(inputScore != null)
        {
            int score=int.Parse(inputScore.text);
            GSMLeaderboard.UpdateScore(score, () =>
            {
                LoadLeaderBoard();
            }, (statusCode, error) =>
            {

            });
        }
    }
}
