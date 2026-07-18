using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Utils
{
    public class PropertyCopier<TParent, TChild> where TParent : class where TChild : class
    {
        public static void Copy(TParent parent, TChild child)
        {
            PropertyInfo[] properties = parent.GetType().GetProperties();
            PropertyInfo[] properties2 = child.GetType().GetProperties();
            PropertyInfo[] array = properties;
            foreach (PropertyInfo propertyInfo in array)
            {
                PropertyInfo[] array3 = properties2;
                foreach (PropertyInfo propertyInfo2 in array3)
                {
                    bool flag = propertyInfo.Name == propertyInfo2.Name && propertyInfo.PropertyType == propertyInfo2.PropertyType;
                    if (flag)
                    {
                        propertyInfo2.SetValue(child, propertyInfo.GetValue(parent));
                        break;
                    }
                }
            }
        }
    }
}
