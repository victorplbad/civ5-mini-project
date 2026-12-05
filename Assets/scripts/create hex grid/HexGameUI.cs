using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class HexGameUI : MonoBehaviour
{

    public HexGrid grid;
    
    HexCell currentCell;

    InputAction mousePosAction;
    InputAction clickAction;

    HexUnit selectedUnit;

    void Awake()
    {
        mousePosAction = InputSystem.actions.FindAction("MousePos");
        clickAction = InputSystem.actions.FindAction("Click");
    }

    void Update()
    {
        if (!EventSystem.current.IsPointerOverGameObject())
        {
            if (clickAction.IsPressed())
            {
                DoSelection();
            }
            else if (selectedUnit)
            {
                DoPathfinding();
            }

        }
    }

    public void SetEditMode(bool toggle)
    {
        
        enabled = !toggle;
        grid.ShowUI(!toggle);
    }

    bool UpdateCurrentCell()
    {
        

        Ray inputRay = Camera.main.ScreenPointToRay(mousePosAction.ReadValue<Vector2>());
        RaycastHit hit;
        if (Physics.Raycast(inputRay, out hit))
        {
            HexCell cell = grid.GetCell(hit.point);
            if (cell != currentCell)
            {
                currentCell = cell;
                return true;
            }
            
        }
        return false;
    }

    void DoSelection()
    {
        UpdateCurrentCell();
        if (currentCell)
        {
            selectedUnit = currentCell.Unit;
        }
    }

    void DoPathfinding()
    {
        if (UpdateCurrentCell())
        {
            if (currentCell)
            {
                grid.FindPath(selectedUnit.Location, currentCell, 24);
            }
            else
            {
                grid.ClearPath();
            }
        }
    }


}