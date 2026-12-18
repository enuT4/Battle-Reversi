using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

public class VideoManager : MonoBehaviour
{
    [SerializeField] private VideoPlayer player;
    private const int videoCount = 6;
    private string[] videoStrings = new string[videoCount];

    private int currentIndex = 0;

    public static VideoManager instance { get; private set; }

    private void Awake()
    {
        SetVideoStringFunc();
    }


    private void Start()
    {
        player.SetDirectAudioMute(0, true);
    }

    private void SetVideoStringFunc()
    {
        for (int ii = 0; ii < 6; ii++)
        {
            videoStrings[ii] = "Video" + (ii + 1) + ".mp4";
        }
    }

    public void PlayVideoFunc(int idx)
    {
        if (player == null) return;
        if (string.IsNullOrEmpty(videoStrings[idx]))
            SetVideoStringFunc();

        

        currentIndex = idx;

        player.Stop();

        player.source = VideoSource.Url;
        player.url = $"{Application.streamingAssetsPath}/Videos/{videoStrings[idx]}";
        player.isLooping = true;
        player.Play();
    }

    public void NextVideoFunc()
    {
        if (currentIndex + 1 >= videoCount) return;
        currentIndex++;
        PlayVideoFunc(currentIndex);
    }

    public void PreviousVideoFunc()
    {
        if (currentIndex - 1 < 0) return;
        currentIndex--;
        PlayVideoFunc(currentIndex);
    }
}
