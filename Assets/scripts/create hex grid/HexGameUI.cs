using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class HexGameUI : MonoBehaviour
{

    public HexGrid grid;
    
    HexCell currentCell;

    InputAction mousePosAction;
    InputAction leftClickAction;
    InputAction rightClickAction;

    HexUnit selectedUnit;

    void Awake()
    {
        mousePosAction = InputSystem.actions.FindAction("MousePos");
        leftClickAction = InputSystem.actions.FindAction("LeftClick");
        rightClickAction = InputSystem.actions.FindAction("RightClick");
    }

    void Update()
    {
        if (!EventSystem.current.IsPointerOverGameObject())
        {
            if (leftClickAction.IsPressed())
            {
                DoSelection();
            }
            else if (selectedUnit)
            {
                if (rightClickAction.IsPressed())
                {
                    DoMove();
                }
                else
                {
                    DoPathfinding();
                }
            }

        }
    }

    public void SetEditMode(bool toggle)
    {
        enabled = !toggle;
        grid.ShowUI(!toggle);
        grid.ClearPath();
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
        grid.ClearPath();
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
            //if (currentCell && selectedUnit.IsValidDestination(currentCell)) // underwater 3.6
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

    //public bool IsValidDestination(HexCell cell) // underwater 3.6
    //{
    //    return !cell.IsUnderwater && !cell.Unit;
    //}

    void DoMove()
    {
        if (grid.HasPath)
        {
            selectedUnit.Location = currentCell;
            grid.ClearPath();
        }
    }

}