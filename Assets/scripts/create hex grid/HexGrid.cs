using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HexGrid : MonoBehaviour
{

    int cellCountX, cellCountZ;

    public int chunkCountX = 4, chunkCountZ = 3;


    public HexCell cellPrefab;
	public Text cellLabelPrefab;
    public HexGridChunk chunkPrefab;

    HexGridChunk[] chunks;
    HexCell[] cells;

    public Color[] colors;

    HexCellPriorityQueue searchFrontier;
    
    int searchFrontierPhase;



    void Awake()
	{
        
        cellCountX = chunkCountX * HexMetrics.chunkSizeX;
        cellCountZ = chunkCountZ * HexMetrics.chunkSizeZ;

        HexMetrics.colors = colors;

        CreateChunks();
        CreateCells();
        
        

    }

    void OnEnable()
    {
        HexMetrics.colors = colors;
    }    

        void CreateChunks()
    {
        chunks = new HexGridChunk[chunkCountX * chunkCountZ];

        for (int z = 0, i = 0; z < chunkCountZ; z++)
        {
            for (int x = 0; x < chunkCountX; x++)
            {
                HexGridChunk chunk = chunks[i++] = Instantiate(chunkPrefab);
                chunk.transform.SetParent(transform);
            }
        }
    }

    void CreateCells()
    {
        cells = new HexCell[cellCountZ * cellCountX];

        for (int z = 0, i = 0; z < cellCountZ; z++)
        {
            for (int x = 0; x < cellCountX; x++)
            {
                CreateCell(x, z, i++);
            }
        }
    }



    public HexCell GetCell(Vector3 position)
    {
        position = transform.InverseTransformPoint(position);
        HexCoordinates coordinates = HexCoordinates.FromPosition(position);
        int index = coordinates.X + coordinates.Z * cellCountX + coordinates.Z / 2;
        return cells[index];
    }


    void CreateCell(int x, int z, int i)
	{
		Vector3 position;
		position.x = (x + z * 0.5f - z / 2) * (HexMetrics.innerRadius * 2f);
		position.y = 0f;
		position.z = z * (HexMetrics.outerRadius * 1.5f);

		HexCell cell = cells[i] = Instantiate<HexCell>(cellPrefab);
		
		cell.transform.localPosition = position;
		cell.coordinates = HexCoordinates.FromOffsetCoordinates(x, z);
        
        if (x > 0)
        {
            cell.SetNeighbor(HexDirection.W, cells[i - 1]);
        }
        if (z > 0)
        {
            if ((z & 1) == 0)
            {
                cell.SetNeighbor(HexDirection.SE, cells[i - cellCountX]);
                if (x > 0)
                {
                    cell.SetNeighbor(HexDirection.SW, cells[i - cellCountX - 1]);
                }
            }
            else
            {
                cell.SetNeighbor(HexDirection.SW, cells[i - cellCountX]);
                if (x < cellCountX - 1)
                {
                    cell.SetNeighbor(HexDirection.SE, cells[i - cellCountX + 1]);
                }
            }
        }


        Text label = Instantiate<Text>(cellLabelPrefab);
		
		label.rectTransform.anchoredPosition = new Vector2(position.x, position.z);
        cell.uiRect = label.rectTransform;


        AddCellToChunk(x, z, cell);
    }

    void AddCellToChunk(int x, int z, HexCell cell)
    {
        int chunkX = x / HexMetrics.chunkSizeX;
        int chunkZ = z / HexMetrics.chunkSizeZ;
        HexGridChunk chunk = chunks[chunkX + chunkZ * chunkCountX];

        int localX = x - chunkX * HexMetrics.chunkSizeX;
        int localZ = z - chunkZ * HexMetrics.chunkSizeZ;
        chunk.AddCell(localX + localZ * HexMetrics.chunkSizeX, cell);

    }

    public HexCell GetCell(HexCoordinates coordinates) /// for paint brush // return if trying to paint more then tiles
    {
        int z = coordinates.Z;
        if (z < 0 || z >= cellCountZ)
        {
            return null;
        }
        int x = coordinates.X + z / 2;
        if (x < 0 || x >= cellCountX)
        {
            return null;
        }
        return cells[x + z * cellCountX];
    }

    
    public void ShowUI(bool visible)
    {
        for (int i = 0; i < chunks.Length; i++)
        {
            chunks[i].ShowUI(visible);
        }
    }
    

    public void Save(BinaryWriter writer)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Save(writer);
        }
    }

    public void Load(BinaryReader reader)
    {
        
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Load(reader);
        }
        for (int i = 0; i < chunks.Length; i++)
        {
            chunks[i].Refresh();
        }
    }

    public void FindPath(HexCell fromCell, HexCell toCell, int speed)
    {
        System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        sw.Start();
        Search(fromCell, toCell, speed);
        sw.Stop();
        Debug.Log(sw.ElapsedMilliseconds);

    }

    void Search(HexCell fromCell, HexCell toCell, int speed)
    {
        searchFrontierPhase += 2;
        if (searchFrontier == null)
        {
            searchFrontier = new HexCellPriorityQueue();
        }
        else
        {
            searchFrontier.Clear();
        }

        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Distance = int.MaxValue;
            cells[i].SetLabel(null);
            cells[i].DisableHighlight();
        }
        fromCell.EnableHighlight(Color.blue);
        

        fromCell.SearchPhase = searchFrontierPhase;
        fromCell.Distance = 0;
        
        searchFrontier.Enqueue(fromCell);

        while (searchFrontier.Count > 0)
        {
            
            HexCell current = searchFrontier.Dequeue();
            

            if (current == toCell)
            {
                

                int safetyCounter = 0;

                while (current != null && current != fromCell)
                {
                
                    int turn = current.Distance / speed;
                    current.SetLabel(turn.ToString());

                    current.EnableHighlight(Color.white);
                    current = current.PathFrom;

                    safetyCounter++;

                    if (safetyCounter > 100)
                    {
                        Debug.LogError("Infinite loop detected!");
                        break;
                    }
                }

               
                toCell.EnableHighlight(Color.red);
                break;
            }

            for (HexDirection d = HexDirection.NE; d <= HexDirection.NW; d++)
            {
                HexCell neighbor = current.GetNeighbor(d);
                if (neighbor == null)
                {
                    continue;
                }
                if (neighbor.IsUnderwater)
                {
                    continue;
                }
                // mountain
                
                HexEdgeType edgeType = current.GetEdgeType(neighbor);
                /*
                 * if (edgeType == HexEdgeType.Cliff)
                {
                    continue;
                }
               */


                int currentTurn = current.Distance / speed;
                int moveCost = 0;

                // roade
                /*
                if (current.HasRoadThroughEdge(d))
                {
                    moveCost  += 1;
                }
                else
                {
                    moveCost  += edgeType == HexEdgeType.Flat ? 5 : 10;
                    //moveCost  += neighbor.UrbanLevel + neighbor.FarmLevel + neighbor.PlantLevel;
                }
                */

               

                int distance = current.Distance + 5 + moveCost; // 5 cost pr cell
                int turn = distance / speed;
                if (turn > currentTurn)
                {
                    distance = turn * speed + moveCost;
                }


                if (neighbor.Distance == int.MaxValue)
                {
                    neighbor.Distance = distance;
                    
                    neighbor.PathFrom = current;
                    neighbor.SearchHeuristic = neighbor.coordinates.DistanceTo(toCell.coordinates);
                    
                    searchFrontier.Enqueue(neighbor);

                }
                else if (distance < neighbor.Distance)
                {
                    int oldPriority = neighbor.SearchPriority;
                    neighbor.Distance = distance;
                    
                    neighbor.PathFrom = current;
                    searchFrontier.Change(neighbor, oldPriority);

                }

                

            }
        }

    }


    public void FindDistancesTo(HexCell cell)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Distance = 0;
        }
    }


}