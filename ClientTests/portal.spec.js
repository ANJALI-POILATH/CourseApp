describe('portal', function () {
    var $httpBackend, $controller, $window;

    beforeEach(module('courseApp'));

    beforeEach(inject(function (_$httpBackend_, _$controller_, _$window_) {
        $httpBackend = _$httpBackend_;
        $controller = _$controller_;
        $window = _$window_;
        $window.sessionStorage.clear();
        $httpBackend.whenGET(/views\/.*/).respond(200, '');
    }));

    afterEach(function () { $window.sessionStorage.clear(); });

    function notices(role, name) {
        $window.sessionStorage.setItem('role', role);
        $window.sessionStorage.setItem('name', name);
        $httpBackend.expectGET('api/notices').respond(200, []);
        var vm = $controller('NoticeController');
        $httpBackend.flush();
        return vm;
    }

    it('does not let a student post or delete notices', function () {
        var vm = notices('Student', 'Asha');

        expect(vm.canPost).toBe(false);
        expect(vm.canDelete({ postedByName: 'Asha' })).toBe(false);
    });

    it('lets a teacher delete only their own notice', function () {
        var vm = notices('Teacher', 'Meera');

        expect(vm.canDelete({ postedByName: 'Meera' })).toBe(true);
        expect(vm.canDelete({ postedByName: 'Ravi' })).toBe(false);
    });

    it('shows attendance as a percentage on the report', function () {
        $httpBackend.expectGET('api/me/report').respond(200, { courses: [] });
        var vm = $controller('ReportController');
        $httpBackend.flush();

        expect(vm.percent({ daysPresent: 3, daysTotal: 4 })).toBe('75%');
        expect(vm.percent({ daysPresent: 0, daysTotal: 0 })).toBe('Not marked yet');
    });

    it('shows an error when the report cannot be loaded', function () {
        $httpBackend.expectGET('api/me/report').respond(500, { message: 'A database error occurred.' });
        var vm = $controller('ReportController');
        $httpBackend.flush();

        expect(vm.error).toBe('A database error occurred.');
    });
});
