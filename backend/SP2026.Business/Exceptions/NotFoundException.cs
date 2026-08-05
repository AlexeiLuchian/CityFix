using System;
using System.Collections.Generic;
using System.Text;

namespace SP2026.Business.Exceptions
{
    public class NotFoundException : Exception
    {
        public NotFoundException()
        { 
        }
        public NotFoundException(string message) : base(message)
        {
        }
        public NotFoundException(string message, Exception inner) : base(message, inner)
        {
        }
    }

}
