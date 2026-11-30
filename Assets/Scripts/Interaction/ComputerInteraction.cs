
using UnityEngine;

public class ComputerInteraction : MonoBehaviour, IInteractable
{
    [Header("상호작용 설정")]
    public string objectName = "컴퓨터";

    private InteractionManager interactionManager;

    private void Start()
    {
        interactionManager =
            FindFirstObjectByType<InteractionManager>();

        if (interactionManager == null)
        {
            Debug.LogError(
                "ComputerInteraction: InteractionManager를 찾을 수 없습니다."
            );
            return;
        }

        interactionManager.Register(transform.position, this);
    }

    private void OnDestroy()
    {
        if (interactionManager != null)
        {
            interactionManager.Unregister(transform.position, this);
        }
    }

    public void Interact()
    {
        Debug.Log(
            $"[상호작용] {objectName}에 상호작용."
        );
    }
}
