using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public class ModFileInfo
{
    public string key { get; set; }
    public long size { get; set; }
    public string etag { get; set; }
    public DateTime uploaded { get; set; }
}
