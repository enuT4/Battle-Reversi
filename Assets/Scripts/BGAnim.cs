using UnityEngine;

public class BGAnim : MemoryPoolObject
{

    [SerializeField] private BGSpawner spawner;
    [SerializeField] float value = 0.0f;
    float bgMoveSpeed = 0.03f;

    RectTransform rt;
    Vector2 startPos;
    Vector2 endPos;

    private void Awake()
    {
        rt = (RectTransform)transform;
        if (!spawner) spawner = FindObjectOfType<BGSpawner>();
    }

    public void InitFunc(Vector2 pos)
    {
        if (!rt) rt = (RectTransform)transform;
        startPos = pos;
        endPos = new Vector2(startPos.x + 1440.0f, startPos.y);
        value = 0.0f;
        rt.anchoredPosition = startPos;
    }

    private void Update()
    {
        BGMoveFunc();
    }

    void BGMoveFunc()
    {
        value += Time.deltaTime * bgMoveSpeed;

        if (value >= 1.0f)
        {
            Vector2 respawnPos = startPos;
            ObjectReturn();
            spawner.SpawnBGFunc(respawnPos);
            return;
        }

        rt.anchoredPosition = Vector2.Lerp(startPos, endPos, value);
    }
}
