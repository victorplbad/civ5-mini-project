using UnityEditor.Timeline.Actions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.IO;
using Unity.Jobs;

public class HexMapEditor : MonoBehaviour
{

    

    public HexGrid hexGrid;

    


    InputAction clickAction;
    InputAction mousePosAction;
    InputAction leftShiftAction;
    InputAction uKeyAction;

    

    int brushSize;

    OptionalToggle riverMode;

    bool isDrag;
    HexDirection dragDirection;
    HexCell previousCell, searchFromCell, searchToCell;

    int activeTerrainTypeIndex;

    public bool editMode;

    public HexUnit unitPrefab;


    void Awake()
    {
        clickAction = InputSystem.actions.FindAction("Click");
        mousePosAction = InputSystem.actions.FindAction("MousePos");
        leftShiftAction = InputSystem.actions.FindAction("LeftShift");
        uKeyAction = InputSystem.actions.FindAction("UKey");

        

    }


    void Update()
    {
        if (clickAction.IsPressed() && !EventSystem.current.IsPointerOverGameObject())
        {
            HandleInput();
        }
        if (uKeyAction.IsPressed() && !EventSystem.current.IsPointerOverGameObject())
        {
            if (leftShiftAction.IsPressed())
            {
                DestroyUnit();
            }
            else
            {
                CreateUnit();   
            }
            return;
        }
       
        previousCell = null;
    }

    public void SetEditMode()
    {
        if (editMode == true)
        {
            editMode = false;
        }
        else
        {
            editMode = true;
        }
           
        hexGrid.ShowUI(!editMode); // for edit mode
    }


    public void SetTerrainTypeIndex(int index)
    {
        activeTerrainTypeIndex = index;
    }


    HexCell GetCellUnderCursor()
    {
        //Ray inputRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        Ray inputRay = Camera.main.ScreenPointToRay(mousePosAction.ReadValue<Vector2>());
        RaycastHit hit;
        if (Physics.Raycast(inputRay, out hit))
        {
            return hexGrid.GetCell(hit.point);
        }
        return null;
    }

    void CreateUnit()
    {
        HexCell cell = GetCellUnderCursor();
        if (cell && !cell.Unit)
        {
            HexUnit unit = Instantiate(unitPrefab);
            unit.transform.SetParent(hexGrid.transform, false);
            unit.Location = cell;
            unit.Orientation = Random.Range(0f, 360f);
        }
    }

    void DestroyUnit()
    {
        HexCell cell = GetCellUnderCursor();
        if (cell && cell.Unit)
        {
            cell.Unit.Die();
        }
    }



    void HandleInput()
    {
        //Ray inputRay = Camera.main.ScreenPointToRay(mousePosAction.ReadValue<Vector2>());
        //RaycastHit hit;
        //if (Physics.Raycast(inputRay, out hit))
        //{
        //    HexCell currentCell = hexGrid.GetCell(hit.point);
        HexCell currentCell = GetCellUnderCursor();
        if (currentCell)
        {

            if (previousCell && previousCell != currentCell)
            {
                ValidateDrag(currentCell);
            }
            else
            {
                isDrag = false;
            }

            if (editMode)
            {
                EditCells(currentCell);
            }

            else if (leftShiftAction.IsPressed() && searchToCell != currentCell)
            {
                if (searchFromCell)
                {
                    searchFromCell.DisableHighlight();
                }
                if (searchToCell)
                {
                    hexGrid.FindPath(searchFromCell, searchToCell, 24);
                }
                searchFromCell = currentCell;
                searchFromCell.EnableHighlight(Color.blue);
            }
            else if(searchFromCell && searchFromCell != currentCell) 
            {
                searchToCell = currentCell;
                hexGrid.FindPath(searchFromCell, searchToCell, 24); 
                
            }
            
            
            previousCell = currentCell;

        }
        else
        {
            previousCell = null;
        }
    }

    void ValidateDrag(HexCell currentCell)
    {
        for (
            dragDirection = HexDirection.NE;
            dragDirection <= HexDirection.NW;
            dragDirection++
        )
        {
            if (previousCell.GetNeighbor(dragDirection) == currentCell)
            {
                isDrag = true;
                return;
            }
        }
        isDrag = false;
    }

    void EditCells(HexCell center)
    {
        int centerX = center.coordinates.X;
        int centerZ = center.coordinates.Z;

        for (int r = 0, z = centerZ - brushSize; z <= centerZ; z++, r++) /////// top half of brush
        {
            for (int x = centerX - r; x <= centerX + brushSize; x++)
            {
                EditCell(hexGrid.GetCell(new HexCoordinates(x, z)));
            }
        }
        for (int r = 0, z = centerZ + brushSize; z > centerZ; z--, r++) /////// bottom half of brush
        {
            for (int x = centerX - brushSize; x <= centerX + r; x++)
            {
                EditCell(hexGrid.GetCell(new HexCoordinates(x, z)));
            }
        }
    }

    void EditCell(HexCell cell)
    {
        if (cell)
        {
            if (activeTerrainTypeIndex >= 0)
            {
                cell.TerrainTypeIndex = activeTerrainTypeIndex;
            }
            if (riverMode == OptionalToggle.No)
            {
                cell.RemoveRiver();
            }
            else if (isDrag && riverMode == OptionalToggle.Yes)
            {
                HexCell otherCell = cell.GetNeighbor(dragDirection.Opposite());
                if (otherCell)
                {
                    otherCell.SetOutgoingRiver(dragDirection);
                }
            }
        }
    }

    public void SetBrushSize(float size)
    {
        brushSize = (int)size;
    }

   

    enum OptionalToggle
    {
        Ignore, Yes, No
    }

    public void SetRiverMode(int mode)
    {
        riverMode = (OptionalToggle)mode;
    }


    public void Save()
    {
        string path = Path.Combine(Application.persistentDataPath, "test.map");
        using (
            BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
        {
            hexGrid.Save(writer);
        }
    }

    public void Load()
    {
        string path = Path.Combine(Application.persistentDataPath, "test.map");
        using (BinaryReader reader = new BinaryReader(File.OpenRead(path)))
        {
            hexGrid.Load(reader);
        }
    }



}