using UnityEngine;

// 오브젝트 하나가 보여 줄 정보(교과목, 시설 안내 등)를 담는 데이터.
// Project 창에서 Create > Mokwon Quest > Information Data 로 만들 수 있다.
[CreateAssetMenu(fileName = "Info_New", menuName = "Mokwon Quest/Information Data")]
public class InformationData : ScriptableObject
{
    [Header("식별 정보")]
    [Tooltip("수집 여부를 구분하는 고유 ID. 다른 데이터와 겹치면 안 된다.")]
    public string objectID;
    public string roomID;
    public int floor = 4;

    [Header("표시 내용")]
    [Tooltip("오브젝트 종류 (예: 컴퓨터, 게시판, 책)")]
    public string objectType;
    public string title;
    [TextArea(3, 8)]
    public string description;
    [Tooltip("분류 (예: 전공 과목, 시설 안내)")]
    public string category;
    public Sprite icon;

    [Header("진행 조건")]
    [Tooltip("체크하면 해당 층의 필수 수집 정보로 취급한다.")]
    public bool isRequired = true;
}
