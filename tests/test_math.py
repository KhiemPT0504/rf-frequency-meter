"""Independent reference calculations; not a C# runtime test."""
import unittest
class Counter(unittest.TestCase):
    def test_frequency(self):
        for c,r,t,expected in [(62500,0,1000000,1000000),(62500,3,1000000,1000003),(0,15,100000,150),(0,0,100000,0)]:
            self.assertEqual((16*c+r)*1e6/t,expected)
    def test_remainder(self):
        for n in range(1000): self.assertEqual(n//16*16+n%16,n)
if __name__=='__main__': unittest.main()
