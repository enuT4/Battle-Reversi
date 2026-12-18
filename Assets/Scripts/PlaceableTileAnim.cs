using UnityEngine;

public class PlaceableTileAnim : MemoryPoolObject
{
    [SerializeField] private GameObject squareSpriteObj;
    [SerializeField] private GameObject normalTileObj;
    [SerializeField] private GameObject blockTileObj;
    private SpriteRenderer squareSpriteRenderer;
    private SpriteRenderer normalTileSpriteRenderer;
    [SerializeField] private Sprite[] boardSprites;

    //Square
    float squareExpandSpeed = 1f;
    float tempScaleX;
    float tempScaleY;
    float initScaleX = 2.5f;
    float initScaleY = 2.5f;

    Color squareColor;
    float tempColorAlpha;
    float alphaSpeed = 1f;

    private void Awake()
    {
        if (!squareSpriteRenderer) squareSpriteRenderer = squareSpriteObj.GetComponent<SpriteRenderer>();
        if (!normalTileSpriteRenderer) normalTileSpriteRenderer = normalTileObj.GetComponent<SpriteRenderer>();
    }

    void Start() => StartFunc();

    // Start is called before the first frame update
    void StartFunc()
    {
        InitFunc();
    }

    // Update is called once per frame
    void Update()
    {
        ExpandFunc();
    }

    private void OnEnable()
    {
        InitFunc();
    }


    void InitFunc()
    {
        tempScaleX = initScaleX;
        tempScaleY = initScaleY;
        squareSpriteObj.transform.localScale = new Vector2(tempScaleX, tempScaleY);
        squareColor = squareSpriteRenderer.color;
        squareColor.a = 1.0f;
        squareSpriteRenderer.color = squareColor;
    }

    void ExpandFunc()
    {
        tempScaleX = squareSpriteObj.transform.localScale.x;
        tempScaleY = squareSpriteObj.transform.localScale.y;
        tempScaleX += Time.deltaTime * squareExpandSpeed;
        tempScaleY += Time.deltaTime * squareExpandSpeed;
        squareSpriteObj.transform.localScale = new Vector2(tempScaleX, tempScaleY);
        
        tempColorAlpha = squareColor.a;
        tempColorAlpha -= Time.deltaTime * alphaSpeed;
        squareColor.a = tempColorAlpha;
        squareSpriteRenderer.color = squareColor;
        if (tempColorAlpha < 0.0f)
            InitFunc();
    }


    public void SetSpriteFunc(int idx)
    {
        bool isBlockTile = idx == 2;
        blockTileObj.gameObject.SetActive(isBlockTile);
        normalTileObj.gameObject.SetActive(!isBlockTile);

        if (!isBlockTile)
            normalTileSpriteRenderer.sprite = boardSprites[idx];
    }

    public void TurnSquareOn(bool isPlaceable)
    {
        squareSpriteObj.SetActive(isPlaceable);
    }
}
