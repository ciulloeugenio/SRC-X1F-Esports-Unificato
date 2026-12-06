import importlib.util,pathlib,unittest
p=pathlib.Path(__file__).resolve().parents[1]/'scripts/audit-detailed.py';sp=importlib.util.spec_from_file_location('audit',p);m=importlib.util.module_from_spec(sp);sp.loader.exec_module(m)
class ConnectivityTests(unittest.TestCase):
 def test_crossing_without_junction_is_separate(self):
  c=m.Circuit(['W~0 5 10 5~green','W~5 0 5 10~green']);self.assertNotEqual(c.find((0.,5.)),c.find((5.,0.)))
 def test_junction_connects_crossing(self):
  c=m.Circuit(['W~0 5 10 5~green','W~5 0 5 10~green','J~5~5~2.5~red']);self.assertEqual(c.find((0.,5.)),c.find((5.,0.)))
 def test_t_junction(self):
  c=m.Circuit(['W~0 5 10 5~green','W~5 0 5 5~green']);self.assertEqual(c.find((0.,5.)),c.find((5.,0.)))
 def test_net_names_case_insensitive(self):
  c=m.Circuit(['N~0~0~0~blue~D5_32u4','N~10~10~0~blue~D5_32U4']);self.assertEqual(c.find((0.,0.)),c.find((10.,10.)))
 def test_distinct_names_stay_distinct(self):
  c=m.Circuit(['N~0~0~0~blue~VCC','N~10~10~0~blue~VCC5V']);self.assertNotEqual(c.find((0.,0.)),c.find((10.,10.)))
 def test_physical_number_not_display_name(self):
  c=m.Circuit(['LIB~0~0~package`x`~~0~id#@$T~N~0~0~0~blue~~~~~~comment~connector~1~start~t#@$T~P~0~0~0~blue~~~~~~comment~J1~1~start~t#@$P~show~0~6~99~99~0~pin^^10~20^^M 10 20 h 10~red^^1~0~0~0~3~start~~~blue^^1~0~0~0~7~end~~~blue'])
  self.assertEqual(c.pins[0]['number'],'7');self.assertEqual(c.pins[0]['name'],'3');self.assertEqual(c.pins[0]['xy'],(10.,20.))
if __name__=='__main__':unittest.main()
