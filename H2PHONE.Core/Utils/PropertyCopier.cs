using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Utils
{
    public class PropertyCopier<TParent, TChild> where TParent : class where TChild : class
    {
        public static void Copy(TParent parent, TChild child)
        {
            PropertyInfo[] properties = parent.GetType().GetProperties();
            PropertyInfo[] properties2 = child.GetType().GetProperties();
            PropertyInfo[] parentProperties = properties;
            foreach (PropertyInfo propertyInfo in parentProperties)
            {
                PropertyInfo[] childProperties = properties2;
                foreach (PropertyInfo propertyInfo2 in childProperties)
                {
                                        if (propertyInfo.Name == propertyInfo2.Name && propertyInfo.PropertyType == propertyInfo2.PropertyType)
                    {
                        propertyInfo2.SetValue(child, propertyInfo.GetValue(parent));
                        break;
                    }
                }
            }
        }
    }
}
