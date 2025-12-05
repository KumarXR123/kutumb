using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExpressionControl : MonoBehaviour
{
    [SerializeField] private Animator anim;
    [SerializeField] private TextMeshProUGUI expressionText;

    public void SetExpression_Default()
    {
        Debug.Log("Animation Default");
        anim.SetTrigger("Default");
    }

    public void SetExpression_Joy()
    {
        Debug.Log("Animation Joy");
        anim.SetTrigger("Joy");
        expressionText.text = "Expression is : Smile"; 
    }

    public void SetExpression_Sus()
    {
        Debug.Log("Animation Sus");
        anim.SetTrigger("Sus");
        expressionText.text = "Expression is : Sad"; 
    }
}
