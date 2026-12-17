// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MapDataProcessing
{
    class MapDataProcessingMain
    {
        static void Main(string[] args)
        {
            int result = 0;

            if (args.Length < 1)
            {
                Console.WriteLine("usage: MapDataProcessing.exe path1 [path2 ...]");
                result = -1;
            }
            else
            {
                foreach (string path in args)
                {
                    MapDataProcessor mapDataProcessor = new MapDataProcessor(path);
                    result = mapDataProcessor.run();

                    if (result != 0)
                    {
                        Console.WriteLine("Map data processing terminated with errors for file {0}", path);
                        break;
                    }

                    Console.WriteLine("Map data processing terminated successfully for file {0}", path);
                    Console.WriteLine();
                }
            }

            System.Environment.Exit(result);
        }
    }
}
