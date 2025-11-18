using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model
{
    public class RecipeBase: ObservableObject
    {
        public static string RecipeFileExtension = ".rcp";
        public string Name { get; set; }

        public string Description { get; set; }

        public string ProPath { get; set; }

        public string GetFullPath()
        {
            return System.IO.Path.Combine(ProPath, Name + RecipeFileExtension);
        }   
        public RecipeBase Load(string filePath )
        {
            RecipeBase recipe  = new RecipeBase();
            try
            {
                recipe = XmlSerializationHelper.DeserializeFromXml<RecipeBase>(filePath);
            }
            catch
            {
                //报错
            }
            return recipe;
        }


        public bool Save(string filePath)
        {
            try
            {
                XmlSerializationHelper.SerializeToXml<RecipeBase>(this, filePath);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool Run()
        {
            return true;
        }
    }
}
